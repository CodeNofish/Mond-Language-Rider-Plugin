package cool.nofish.mondlanguage

import com.intellij.openapi.util.Key
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.tree.IElementType
import com.intellij.psi.util.CachedValue
import com.intellij.psi.util.CachedValueProvider
import com.intellij.psi.util.CachedValuesManager
import com.intellij.psi.util.PsiModificationTracker
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.MondDiagnostics.Diagnostic
import cool.nofish.mondlanguage.psi.MondFromImportStatement
import cool.nofish.mondlanguage.psi.MondImportStatement
import cool.nofish.mondlanguage.psi.MondModuleReference
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull
import org.jetbrains.annotations.Nullable
import java.util.IdentityHashMap
import java.util.LinkedHashMap

object MondFileAnalysis {
    private val DIAGNOSTICS_KEY = Key<CachedValue<List<Diagnostic>>>("mond.diagnostics")
    private val ASSIGN_OPERATORS = setOf(
        MondTypes.ASSIGN, MondTypes.PLUS_EQ, MondTypes.MINUS_EQ, MondTypes.STAR_EQ,
        MondTypes.SLASH_EQ, MondTypes.PERCENT_EQ, MondTypes.STARSTAR_EQ, MondTypes.AMP_EQ,
        MondTypes.PIPE_EQ, MondTypes.CARET_EQ, MondTypes.SHL_EQ, MondTypes.SHR_EQ
    )
    private val READ_ONLY_KINDS = setOf(
        MondTypes.TRUE, MondTypes.FALSE, MondTypes.NULL, MondTypes.UNDEFINED, MondTypes.NAN,
        MondTypes.INFINITY, MondTypes.NUMBER, MondTypes.STRING, MondTypes.RPAREN
    )
    private val JUMP_TYPES = setOf(MondTypes.BREAK, MondTypes.CONTINUE)
    private val BREAK_TYPES = setOf(MondTypes.BREAK)
    private val CONTINUE_TYPES = setOf(
        MondTypes.FOR_STATEMENT, MondTypes.FOREACH_STATEMENT, MondTypes.WHILE_STATEMENT,
        MondTypes.DO_WHILE_STATEMENT
    )
    private val LOOP_TYPES = setOf(
        MondTypes.FOR_STATEMENT, MondTypes.FOREACH_STATEMENT, MondTypes.WHILE_STATEMENT,
        MondTypes.DO_WHILE_STATEMENT, MondTypes.SWITCH_STATEMENT
    )
    private val SEQ_TYPES = setOf(MondTypes.SEQ_DECLARATION, MondTypes.SEQ_EXPRESSION)
    private val BAD_FOR_INIT_TYPES = setOf(
        MondTypes.IF_STATEMENT, MondTypes.SWITCH_STATEMENT, MondTypes.FOR_STATEMENT,
        MondTypes.FOREACH_STATEMENT, MondTypes.WHILE_STATEMENT, MondTypes.DO_WHILE_STATEMENT
    )
    private val BUILTIN_OPERATORS = setOf(
        "+", "-", "*", "/", "%", "**", "==", "!=", "<", ">", "<=", ">=",
        "&", "|", "^", "<<", ">>", "!", "~", "=", "+=", "-=", "*=", "/=", "%="
    )
    private val CASE_LITERALS = setOf(
        MondTypes.NUMBER, MondTypes.STRING, MondTypes.TRUE, MondTypes.FALSE,
        MondTypes.NULL, MondTypes.UNDEFINED, MondTypes.NAN, MondTypes.INFINITY
    )

    @JvmStatic
    @NotNull
    fun diagnostics(@NotNull file: PsiFile): List<Diagnostic> =
        CachedValuesManager.getManager(file.project).getCachedValue<List<Diagnostic>>(file, DIAGNOSTICS_KEY, {
            CachedValueProvider.Result.create(
                analyze(file),
                PsiModificationTracker.getInstance(file.project),
                MondUtil.settings(file.project)
            )
        }, false)

    @NotNull
    private fun analyze(@NotNull file: PsiFile): List<Diagnostic> {
        val settings = MondUtil.settings(file.project)
        val diagnostics = ArrayList<Diagnostic>()
        val usages = IdentityHashMap<PsiElement, Int>()
        val declarationNames = IdentityHashMap<PsiElement, String>()

        for (declaration in MondUtil.declarationsInFile(file)) {
            val name = MondUtil.nameOf(declaration)
            if (name != null) declarationNames[declaration] = name
        }

        collectDuplicateDeclarations(file, diagnostics)
        collectIdentifierChecks(file, diagnostics, usages, settings)
        collectLvalueChecks(file, diagnostics)
        collectModuleChecks(file, diagnostics)
        collectSwitchChecks(file, diagnostics)
        collectControlFlowChecks(file, diagnostics)
        collectDestructuringChecks(file, diagnostics)
        collectDecoratorChecks(file, diagnostics)
        collectUdoChecks(file, diagnostics)
        collectUnusedBindings(diagnostics, usages, declarationNames)
        return diagnostics.toList()
    }

    private fun collectDuplicateDeclarations(@NotNull file: PsiFile, @NotNull diagnostics: MutableList<Diagnostic>) {
        val seen = IdentityHashMap<PsiElement, MutableMap<String, PsiElement>>()
        for (declaration in MondUtil.declarationsInFile(file)) {
            val name = MondUtil.nameOf(declaration) ?: continue
            val scope = MondScopeResolver.scopeOf(declaration.parent) ?: continue
            val byScope = seen.getOrPut(scope) { LinkedHashMap() }
            if (byScope.containsKey(name)) {
                diagnostics.add(
                    if (scope.node.elementType == MondTypes.PARAMETER_LIST)
                        MondDiagnostics.duplicateParameter(declaration, name)
                    else
                        MondDiagnostics.duplicateDeclaration(declaration, name)
                )
            } else {
                byScope[name] = declaration
            }
        }
    }

    private fun collectIdentifierChecks(
        @NotNull file: PsiFile,
        @NotNull diagnostics: MutableList<Diagnostic>,
        @NotNull usages: MutableMap<PsiElement, Int>,
        @NotNull settings: MondProjectSettings
    ) {
        for (identifier in PsiTreeUtil.findChildrenOfType(file, PsiElement::class.java)) {
            if (identifier.node.elementType != MondTypes.IDENTIFIER) continue
            if (MondUtil.isDeclarationName(identifier) || MondUtil.isImportSourceName(identifier)) continue
            if (MondUtil.isMemberAccess(identifier) || MondUtil.isModuleName(identifier)
                || MondUtil.isObjectKey(identifier)) continue
            val nextLeaf = PsiTreeUtil.nextVisibleLeaf(identifier)
            if (nextLeaf != null && (nextLeaf.node.elementType == MondTypes.COLON
                    || nextLeaf.node.elementType == MondTypes.LPAREN)) continue

            val name = identifier.text
            if (isDecoratorName(identifier)) {
                val decorator = MondScopeResolver.resolve(identifier, name)
                if (decorator.isEmpty()) {
                    diagnostics.add(MondDiagnostics.unresolvedDecorator(identifier, name))
                } else if (decorator.none { isCallable(it) }) {
                    diagnostics.add(MondDiagnostics.decoratorNotCallable(identifier, name))
                }
                continue
            }

            val symbols = MondScopeResolver.resolve(identifier, name)
            if (symbols.isEmpty() && !settings.isUseImplicitGlobals() && !name.startsWith("op_")
                && !hasParameterNamed(file, name)) {
                diagnostics.add(MondDiagnostics.undefinedVariable(identifier, name))
                continue
            }
            for (symbol in symbols) {
                val declaration = symbol.declaration()
                if (declaration != null) {
                    usages[declaration] = (usages[declaration] ?: 0) + 1
                }
            }
            if (isAssignmentTarget(identifier)) {
                if (symbols.any { it.kind() == MondSymbol.Kind.CONST }) {
                    diagnostics.add(MondDiagnostics.constReassignment(identifier, name))
                } else if (symbols.any { it.readOnly() }) {
                    diagnostics.add(MondDiagnostics.readonlyAssignment(identifier, name))
                }
            }
        }
    }

    private fun isCallable(@NotNull symbol: MondSymbol): Boolean = when (symbol.kind()) {
        MondSymbol.Kind.FUNCTION, MondSymbol.Kind.SEQ, MondSymbol.Kind.UDO,
        MondSymbol.Kind.MODULE, MondSymbol.Kind.BUILTIN, MondSymbol.Kind.IMPORT_BINDING -> true

        else -> false
    }

    private fun collectLvalueChecks(@NotNull file: PsiFile, @NotNull diagnostics: MutableList<Diagnostic>) {
        for (operator in PsiTreeUtil.findChildrenOfType(file, PsiElement::class.java)) {
            if (!ASSIGN_OPERATORS.contains(operator.node.elementType)) continue
            val left = PsiTreeUtil.prevVisibleLeaf(operator) ?: continue
            val type = left.node.elementType
            if (type == MondTypes.IDENTIFIER || type == MondTypes.RBRACKET
                || type == MondTypes.BACKTICK_IDENTIFIER) continue
            if (READ_ONLY_KINDS.contains(type)) diagnostics.add(MondDiagnostics.invalidLvalue(left))
        }
    }

    private fun collectModuleChecks(@NotNull file: PsiFile, @NotNull diagnostics: MutableList<Diagnostic>) {
        for (statement in PsiTreeUtil.findChildrenOfType(file, MondImportStatement::class.java)) {
            checkModuleReference(statement, diagnostics)
        }
        for (statement in PsiTreeUtil.findChildrenOfType(file, MondFromImportStatement::class.java)) {
            checkModuleReference(statement, diagnostics)
        }
        for (binding in MondModuleIndex.importBindings(file)) {
            if (binding.kind() != MondSymbol.Kind.MODULE) continue
            val declaration = binding.declaration()
            if (!MondModuleIndex.isValidBoundName(binding.name()) && declaration != null) {
                diagnostics.add(MondDiagnostics.invalidImportBinding(declaration, binding.name()))
            }
        }
        for (element in PsiTreeUtil.findChildrenOfType(file, PsiElement::class.java)) {
            if (element.node.elementType != MondTypes.EXPORT_STATEMENT) continue
            if (!validExport(element)) diagnostics.add(MondDiagnostics.illegalExport(element))
        }
        for (string in PsiTreeUtil.findChildrenOfType(file, PsiElement::class.java)) {
            if (string.node.elementType != MondTypes.STRING || !MondUtil.isRequireArgument(string)) continue
            val name = MondModuleIndex.normalizeModuleName(string.text)
            if (MondModuleIndex.resolveModule(file, name).isEmpty()) {
                diagnostics.add(MondDiagnostics.unresolvedRequire(string, name))
            }
        }
    }

    private fun validExport(@NotNull statement: PsiElement): Boolean {
        var valid = false
        val node = statement.node ?: return false
        for (child in node.getChildren(null)) {
            val type = child.elementType
            if (type == MondTypes.STAR
                && PsiTreeUtil.findChildOfType(statement, MondModuleReference::class.java) != null) {
                return true
            }
            if (type == MondTypes.CONST_DECLARATION || type == MondTypes.FUNCTION_DECLARATION
                || type == MondTypes.SEQ_DECLARATION) valid = true
            if (type == MondTypes.UDO_DECLARATION || type == MondTypes.VAR_DECLARATION) return false
        }
        return valid
    }

    private fun checkModuleReference(@NotNull statement: PsiElement, @NotNull diagnostics: MutableList<Diagnostic>) {
        val reference = PsiTreeUtil.findChildOfType(statement, MondModuleReference::class.java) ?: return
        val name = MondModuleIndex.moduleName(reference)
        if (MondModuleIndex.resolveModule(statement, name).isEmpty()) {
            diagnostics.add(MondDiagnostics.moduleNotFound(reference, name))
        }
    }

    private fun collectSwitchChecks(@NotNull file: PsiFile, @NotNull diagnostics: MutableList<Diagnostic>) {
        val casesBySwitch = IdentityHashMap<PsiElement, MutableMap<String, PsiElement>>()
        val defaultsBySwitch = IdentityHashMap<PsiElement, Int>()
        for (clause in elementsOfType(file, MondTypes.CASE_CLAUSE)) {
            val switchStatement = nearestAncestorOfType(clause, MondTypes.SWITCH_STATEMENT) ?: continue
            var isDefault = true
            val label = StringBuilder()
            for (child in PsiTreeUtil.findChildrenOfType(clause, PsiElement::class.java)) {
                val type = child.node.elementType
                if (type == MondTypes.CASE) {
                    isDefault = false
                } else if (CASE_LITERALS.contains(type)) {
                    label.append(child.text)
                }
            }
            if (isDefault) {
                val count = (defaultsBySwitch[switchStatement] ?: 0) + 1
                defaultsBySwitch[switchStatement] = count
                if (count > 1) diagnostics.add(MondDiagnostics.duplicateDefault(clause))
                continue
            }
            val key = label.toString()
            if (key.isEmpty()) continue
            val cases = casesBySwitch.getOrPut(switchStatement) { LinkedHashMap() }
            if (cases.containsKey(key)) {
                diagnostics.add(MondDiagnostics.duplicateCase(clause, key))
            } else {
                cases[key] = clause
            }
        }
        val armsByParent = LinkedHashMap<PsiElement, MutableList<PsiElement>>()
        for (arm in elementsOfType(file, MondTypes.SWITCH_ARM)) {
            armsByParent.getOrPut(arm.parent) { ArrayList() }.add(arm)
        }
        for (entry in armsByParent.entries) {
            val arms = entry.value
            var discardIndex = -1
            for (i in arms.indices) {
                val arm = arms[i]
                val armText = arm.text
                val arrow = armText.indexOf("=>")
                val head = if (arrow < 0) armText.trim() else armText.substring(0, arrow).trim()
                val discard = head == "_" || head.startsWith("_ ")
                if (discard) {
                    if (head != "_") diagnostics.add(MondDiagnostics.discardWithGuard(arm))
                    if (discardIndex >= 0 || i != arms.size - 1) {
                        diagnostics.add(MondDiagnostics.switchArmAfterDiscard(arm))
                    }
                    discardIndex = i
                } else if (discardIndex >= 0) {
                    diagnostics.add(MondDiagnostics.switchArmAfterDiscard(arm))
                }
            }
            if (discardIndex < 0 && arms.isNotEmpty()) {
                diagnostics.add(MondDiagnostics.switchExprMissingDiscard(entry.key))
            }
        }
    }

    private fun collectControlFlowChecks(@NotNull file: PsiFile, @NotNull diagnostics: MutableList<Diagnostic>) {
        for (element in PsiTreeUtil.findChildrenOfType(file, PsiElement::class.java)) {
            val type = element.node.elementType
            if (BREAK_TYPES.contains(type) && !hasAncestorOfType(element, LOOP_TYPES)) {
                diagnostics.add(MondDiagnostics.unresolvedJump(element, element.text))
            }
            if (type == MondTypes.CONTINUE && !hasAncestorOfType(element, CONTINUE_TYPES)) {
                diagnostics.add(MondDiagnostics.unresolvedJump(element, element.text))
            }
            if (type == MondTypes.YIELD && !hasAncestorOfType(element, SEQ_TYPES)) {
                diagnostics.add(MondDiagnostics.yieldInFunction(element))
            }
            if (type == MondTypes.FOR_STATEMENT) {
                val firstSemicolon = elementOfType(element, MondTypes.SEMICOLON)
                val semicolonRange = firstSemicolon?.textRange
                val limit = if (semicolonRange == null) element.textRange!!.endOffset else semicolonRange.startOffset
                for (child in PsiTreeUtil.findChildrenOfType(element, PsiElement::class.java)) {
                    val range = child.textRange
                    if (range == null || range.startOffset >= limit) break
                    if (BAD_FOR_INIT_TYPES.contains(child.node.elementType)) {
                        diagnostics.add(MondDiagnostics.badForInitializer(child))
                        break
                    }
                }
            }
        }
    }

    private fun collectDestructuringChecks(@NotNull file: PsiFile, @NotNull diagnostics: MutableList<Diagnostic>) {
        for (destructuring in elementsOfType(file, MondTypes.ARRAY_DESTRUCTURING)) {
            var slices = 0
            for (child in PsiTreeUtil.findChildrenOfType(destructuring, PsiElement::class.java)) {
                if (child.node.elementType == MondTypes.ELLIPSIS) slices++
            }
            if (slices > 1) diagnostics.add(MondDiagnostics.multipleDestructSlices(destructuring))
        }
    }

    private fun collectDecoratorChecks(@NotNull file: PsiFile, @NotNull diagnostics: MutableList<Diagnostic>) {
        for (decorator in PsiTreeUtil.findChildrenOfType(file, PsiElement::class.java)) {
            if (decorator.node.elementType != MondTypes.DECORATOR) continue
            val statement = decorator.parent
            if (statement == null || statement.node.elementType != MondTypes.DECORATOR_STATEMENT) continue
            var valid = false
            for (child in statement.children) {
                val type = child.node.elementType
                if (type == MondTypes.VAR_DECLARATION || type == MondTypes.CONST_DECLARATION
                    || type == MondTypes.FUNCTION_DECLARATION || type == MondTypes.SEQ_DECLARATION) {
                    valid = true
                    break
                }
            }
            if (!valid) diagnostics.add(MondDiagnostics.invalidDecoratorTarget(decorator))
        }
    }

    private fun collectUdoChecks(@NotNull file: PsiFile, @NotNull diagnostics: MutableList<Diagnostic>) {
        for (udo in elementsOfType(file, MondTypes.UDO_DECLARATION)) {
            val parameters = elementsOfType(udo, MondTypes.PARAMETER)
            if (parameters.size != 1 && parameters.size != 2) {
                diagnostics.add(MondDiagnostics.udoArity(udo))
            }
            for (parameter in parameters) {
                if (elementOfType(parameter, MondTypes.ELLIPSIS) != null) {
                    diagnostics.add(MondDiagnostics.udoEllipsis(parameter))
                    break
                }
            }
            val operator = elementOfType(udo, MondTypes.UDO_OP)
            if (operator != null && BUILTIN_OPERATORS.contains(operator.text)) {
                diagnostics.add(MondDiagnostics.builtinOperatorOverride(operator, operator.text))
            }
        }
    }

    private fun collectUnusedBindings(
        @NotNull diagnostics: MutableList<Diagnostic>,
        @NotNull usages: MutableMap<PsiElement, Int>,
        @NotNull declarationNames: MutableMap<PsiElement, String>
    ) {
        for (entry in declarationNames.entries) {
            val declaration = entry.key
            val name = entry.value
            if (name.startsWith("_")) continue
            val kind = MondModuleIndex.declarationKind(declaration)
            if (kind != MondSymbol.Kind.VAR && kind != MondSymbol.Kind.CONST
                && kind != MondSymbol.Kind.PARAMETER && kind != MondSymbol.Kind.IMPORT_BINDING
                && kind != MondSymbol.Kind.DESTRUCTURED_BINDING) continue
            if (MondUtil.isTopLevelDeclaration(declaration)) continue
            if ((usages[declaration] ?: 0) == 0) {
                diagnostics.add(MondDiagnostics.unusedBinding(declaration, name))
            }
        }
    }

    private fun isAssignmentTarget(@NotNull identifier: PsiElement): Boolean {
        val next = PsiTreeUtil.nextVisibleLeaf(identifier)
        val previous = PsiTreeUtil.prevVisibleLeaf(identifier)
        return (next != null && (ASSIGN_OPERATORS.contains(next.node.elementType)
                || next.node.elementType == MondTypes.PLUS_PLUS
                || next.node.elementType == MondTypes.MINUS_MINUS))
                || (previous != null && (previous.node.elementType == MondTypes.PLUS_PLUS
                || previous.node.elementType == MondTypes.MINUS_MINUS))
    }

    private fun isDecoratorName(@NotNull identifier: PsiElement): Boolean {
        val previous = PsiTreeUtil.prevVisibleLeaf(identifier)
        return previous != null && previous.node.elementType == MondTypes.AT
                && hasAncestorOfType(identifier, setOf(MondTypes.DECORATOR))
    }

    private fun hasParameterNamed(@NotNull file: PsiFile, @NotNull name: String): Boolean {
        for (element in PsiTreeUtil.findChildrenOfType(file, PsiElement::class.java)) {
            val node = element.node ?: continue
            val type = node.elementType
            if (type == MondTypes.PARAMETER && name == MondUtil.nameOf(element)) return true
            val parent = element.parent
            if (type == MondTypes.IDENTIFIER && name == element.text && parent != null
                && parent.node != null && parent.node.elementType == MondTypes.ARROW_EXPRESSION) return true
        }
        return false
    }

    @Nullable
    private fun nearestAncestorOfType(@NotNull element: PsiElement, @NotNull type: IElementType): PsiElement? {
        var current: PsiElement? = element.parent
        while (current != null) {
            val node = current.node
            if (node != null && node.elementType == type) return current
            current = current.parent
        }
        return null
    }

    private fun hasAncestorOfType(@NotNull element: PsiElement, @NotNull types: Set<IElementType>): Boolean {
        var current: PsiElement? = element.parent
        while (current != null) {
            val node = current.node
            if (node != null && types.contains(node.elementType)) return true
            current = current.parent
        }
        return false
    }

    private fun elementsOfType(@NotNull root: PsiElement, @NotNull type: IElementType): List<PsiElement> {
        val result = ArrayList<PsiElement>()
        for (element in PsiTreeUtil.findChildrenOfType(root, PsiElement::class.java)) {
            if (element.node.elementType == type) result.add(element)
        }
        return result
    }

    @Nullable
    private fun elementOfType(@NotNull root: PsiElement, @NotNull type: IElementType): PsiElement? {
        for (element in PsiTreeUtil.findChildrenOfType(root, PsiElement::class.java)) {
            if (element.node.elementType == type) return element
        }
        return null
    }
}
