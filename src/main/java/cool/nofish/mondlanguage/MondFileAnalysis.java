package cool.nofish.mondlanguage;

import com.intellij.openapi.util.Key;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.util.CachedValue;
import com.intellij.psi.util.CachedValueProvider;
import com.intellij.psi.util.CachedValuesManager;
import com.intellij.psi.util.PsiModificationTracker;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.MondDiagnostics.Diagnostic;
import cool.nofish.mondlanguage.psi.MondFromImportStatement;
import cool.nofish.mondlanguage.psi.MondImportStatement;
import cool.nofish.mondlanguage.psi.MondModuleReference;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.HashSet;
import java.util.IdentityHashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;

public final class MondFileAnalysis {
    private static final Key<CachedValue<List<Diagnostic>>> DIAGNOSTICS_KEY = new Key<>("mond.diagnostics");
    private static final Set<IElementType> ASSIGN_OPERATORS = Set.of(
            MondTypes.ASSIGN, MondTypes.PLUS_EQ, MondTypes.MINUS_EQ, MondTypes.STAR_EQ,
            MondTypes.SLASH_EQ, MondTypes.PERCENT_EQ, MondTypes.STARSTAR_EQ, MondTypes.AMP_EQ,
            MondTypes.PIPE_EQ, MondTypes.CARET_EQ, MondTypes.SHL_EQ, MondTypes.SHR_EQ
    );
    private static final Set<IElementType> READ_ONLY_KINDS = Set.of(
            MondTypes.TRUE, MondTypes.FALSE, MondTypes.NULL, MondTypes.UNDEFINED, MondTypes.NAN,
            MondTypes.INFINITY, MondTypes.NUMBER, MondTypes.STRING, MondTypes.RPAREN
    );
    private static final Set<IElementType> JUMP_TYPES = Set.of(MondTypes.BREAK, MondTypes.CONTINUE);
    private static final Set<IElementType> BREAK_TYPES = Set.of(MondTypes.BREAK);
    private static final Set<IElementType> CONTINUE_TYPES = Set.of(
            MondTypes.FOR_STATEMENT, MondTypes.FOREACH_STATEMENT, MondTypes.WHILE_STATEMENT,
            MondTypes.DO_WHILE_STATEMENT
    );
    private static final Set<IElementType> LOOP_TYPES = Set.of(
            MondTypes.FOR_STATEMENT, MondTypes.FOREACH_STATEMENT, MondTypes.WHILE_STATEMENT,
            MondTypes.DO_WHILE_STATEMENT, MondTypes.SWITCH_STATEMENT
    );
    private static final Set<IElementType> SEQ_TYPES = Set.of(MondTypes.SEQ_DECLARATION, MondTypes.SEQ_EXPRESSION);
    private static final Set<IElementType> BAD_FOR_INIT_TYPES = Set.of(
            MondTypes.IF_STATEMENT, MondTypes.SWITCH_STATEMENT, MondTypes.FOR_STATEMENT,
            MondTypes.FOREACH_STATEMENT, MondTypes.WHILE_STATEMENT, MondTypes.DO_WHILE_STATEMENT
    );
    private static final Set<String> BUILTIN_OPERATORS = Set.of(
            "+", "-", "*", "/", "%", "**", "==", "!=", "<", ">", "<=", ">=",
            "&", "|", "^", "<<", ">>", "!", "~", "=", "+=", "-=", "*=", "/=", "%="
    );
    private static final Set<IElementType> CASE_LITERALS = Set.of(
            MondTypes.NUMBER, MondTypes.STRING, MondTypes.TRUE, MondTypes.FALSE,
            MondTypes.NULL, MondTypes.UNDEFINED, MondTypes.NAN, MondTypes.INFINITY
    );

    private MondFileAnalysis() {
    }

    @NotNull
    public static List<Diagnostic> diagnostics(@NotNull PsiFile file) {
        return CachedValuesManager.getManager(file.getProject()).getCachedValue(file, DIAGNOSTICS_KEY, () ->
                CachedValueProvider.Result.create(analyze(file),
                        PsiModificationTracker.getInstance(file.getProject()),
                        MondUtil.settings(file.getProject())), false);
    }

    @NotNull
    private static List<Diagnostic> analyze(@NotNull PsiFile file) {
        MondProjectSettings settings = MondUtil.settings(file.getProject());
        List<Diagnostic> diagnostics = new ArrayList<>();
        Map<PsiElement, Integer> usages = new IdentityHashMap<>();
        Map<PsiElement, String> declarationNames = new IdentityHashMap<>();

        for (PsiElement declaration : MondUtil.declarationsInFile(file)) {
            String name = MondUtil.nameOf(declaration);
            if (name != null) declarationNames.put(declaration, name);
        }

        collectDuplicateDeclarations(file, diagnostics);
        collectIdentifierChecks(file, diagnostics, usages, settings);
        collectLvalueChecks(file, diagnostics);
        collectModuleChecks(file, diagnostics);
        collectSwitchChecks(file, diagnostics);
        collectControlFlowChecks(file, diagnostics);
        collectDestructuringChecks(file, diagnostics);
        collectDecoratorChecks(file, diagnostics);
        collectUdoChecks(file, diagnostics);
        collectUnusedBindings(diagnostics, usages, declarationNames);
        return List.copyOf(diagnostics);
    }

    private static void collectDuplicateDeclarations(@NotNull PsiFile file, @NotNull List<Diagnostic> diagnostics) {
        Map<PsiElement, Map<String, PsiElement>> seen = new IdentityHashMap<>();
        for (PsiElement declaration : MondUtil.declarationsInFile(file)) {
            String name = MondUtil.nameOf(declaration);
            if (name == null) continue;
            PsiElement scope = MondScopeResolver.scopeOf(declaration.getParent());
            if (scope == null) continue;
            Map<String, PsiElement> byScope = seen.computeIfAbsent(scope, ignored -> new LinkedHashMap<>());
            if (byScope.containsKey(name)) {
                diagnostics.add(scope.getNode().getElementType() == MondTypes.PARAMETER_LIST
                        ? MondDiagnostics.duplicateParameter(declaration, name)
                        : MondDiagnostics.duplicateDeclaration(declaration, name));
            } else {
                byScope.put(name, declaration);
            }
        }
    }

    private static void collectIdentifierChecks(@NotNull PsiFile file, @NotNull List<Diagnostic> diagnostics,
                                                @NotNull Map<PsiElement, Integer> usages,
                                                @NotNull MondProjectSettings settings) {
        for (PsiElement identifier : PsiTreeUtil.findChildrenOfType(file, PsiElement.class)) {
            if (identifier.getNode().getElementType() != MondTypes.IDENTIFIER) continue;
            if (MondUtil.isDeclarationName(identifier) || MondUtil.isImportSourceName(identifier)) continue;
            if (MondUtil.isMemberAccess(identifier) || MondUtil.isModuleName(identifier)
                    || MondUtil.isObjectKey(identifier)) continue;
            PsiElement nextLeaf = PsiTreeUtil.nextVisibleLeaf(identifier);
            if (nextLeaf != null && (nextLeaf.getNode().getElementType() == MondTypes.COLON
                    || nextLeaf.getNode().getElementType() == MondTypes.LPAREN)) continue;

            String name = identifier.getText();
            if (isDecoratorName(identifier)) {
                List<MondSymbol> decorator = MondScopeResolver.resolve(identifier, name);
                if (decorator.isEmpty()) {
                    diagnostics.add(MondDiagnostics.unresolvedDecorator(identifier, name));
                } else if (decorator.stream().noneMatch(MondFileAnalysis::isCallable)) {
                    diagnostics.add(MondDiagnostics.decoratorNotCallable(identifier, name));
                }
                continue;
            }

            List<MondSymbol> symbols = MondScopeResolver.resolve(identifier, name);
            if (symbols.isEmpty() && !settings.isUseImplicitGlobals() && !name.startsWith("op_")
                    && !hasParameterNamed(file, name)) {
                diagnostics.add(MondDiagnostics.undefinedVariable(identifier, name));
                continue;
            }
            for (MondSymbol symbol : symbols) {
                if (symbol.declaration() != null) {
                    usages.merge(symbol.declaration(), 1, Integer::sum);
                }
            }
            if (isAssignmentTarget(identifier)) {
                if (symbols.stream().anyMatch(symbol -> symbol.kind() == MondSymbol.Kind.CONST)) {
                    diagnostics.add(MondDiagnostics.constReassignment(identifier, name));
                } else if (symbols.stream().anyMatch(MondSymbol::readOnly)) {
                    diagnostics.add(MondDiagnostics.readonlyAssignment(identifier, name));
                }
            }
        }
    }

    private static boolean isCallable(@NotNull MondSymbol symbol) {
        return switch (symbol.kind()) {
            case FUNCTION, SEQ, UDO, MODULE, BUILTIN, IMPORT_BINDING -> true;
            default -> false;
        };
    }

    private static void collectLvalueChecks(@NotNull PsiFile file, @NotNull List<Diagnostic> diagnostics) {
        for (PsiElement operator : PsiTreeUtil.findChildrenOfType(file, PsiElement.class)) {
            if (!ASSIGN_OPERATORS.contains(operator.getNode().getElementType())) continue;
            PsiElement left = PsiTreeUtil.prevVisibleLeaf(operator);
            if (left == null) continue;
            IElementType type = left.getNode().getElementType();
            if (type == MondTypes.IDENTIFIER || type == MondTypes.RBRACKET
                    || type == MondTypes.BACKTICK_IDENTIFIER) continue;
            if (READ_ONLY_KINDS.contains(type)) diagnostics.add(MondDiagnostics.invalidLvalue(left));
        }
    }

    private static void collectModuleChecks(@NotNull PsiFile file, @NotNull List<Diagnostic> diagnostics) {
        for (MondImportStatement statement : PsiTreeUtil.findChildrenOfType(file, MondImportStatement.class)) {
            checkModuleReference(statement, diagnostics);
        }
        for (MondFromImportStatement statement : PsiTreeUtil.findChildrenOfType(file, MondFromImportStatement.class)) {
            checkModuleReference(statement, diagnostics);
        }
        for (MondSymbol binding : MondModuleIndex.importBindings(file)) {
            if (binding.kind() != MondSymbol.Kind.MODULE) continue;
            if (!MondModuleIndex.isValidBoundName(binding.name()) && binding.declaration() != null) {
                diagnostics.add(MondDiagnostics.invalidImportBinding(binding.declaration(), binding.name()));
            }
        }
        for (PsiElement element : PsiTreeUtil.findChildrenOfType(file, PsiElement.class)) {
            if (element.getNode().getElementType() != MondTypes.EXPORT_STATEMENT) continue;
            if (!validExport(element)) diagnostics.add(MondDiagnostics.illegalExport(element));
        }
        for (PsiElement string : PsiTreeUtil.findChildrenOfType(file, PsiElement.class)) {
            if (string.getNode().getElementType() != MondTypes.STRING || !MondUtil.isRequireArgument(string)) continue;
            String name = MondModuleIndex.normalizeModuleName(string.getText());
            if (MondModuleIndex.resolveModule(file, name).isEmpty()) {
                diagnostics.add(MondDiagnostics.unresolvedRequire(string, name));
            }
        }
    }

    private static boolean validExport(@NotNull PsiElement statement) {
        boolean valid = false;
        if (statement.getNode() == null) return false;
        for (com.intellij.lang.ASTNode child : statement.getNode().getChildren(null)) {
            var type = child.getElementType();
            if (type == MondTypes.STAR && PsiTreeUtil.findChildOfType(statement, MondModuleReference.class) != null) {
                return true;
            }
            if (type == MondTypes.CONST_DECLARATION || type == MondTypes.FUNCTION_DECLARATION
                    || type == MondTypes.SEQ_DECLARATION) valid = true;
            if (type == MondTypes.UDO_DECLARATION || type == MondTypes.VAR_DECLARATION) return false;
        }
        return valid;
    }

    private static void checkModuleReference(@NotNull PsiElement statement, @NotNull List<Diagnostic> diagnostics) {
        MondModuleReference reference = PsiTreeUtil.findChildOfType(statement, MondModuleReference.class);
        if (reference == null) return;
        String name = MondModuleIndex.moduleName(reference);
        if (MondModuleIndex.resolveModule(statement, name).isEmpty()) {
            diagnostics.add(MondDiagnostics.moduleNotFound(reference, name));
        }
    }

    private static void collectSwitchChecks(@NotNull PsiFile file, @NotNull List<Diagnostic> diagnostics) {
        Map<PsiElement, Map<String, PsiElement>> casesBySwitch = new IdentityHashMap<>();
        Map<PsiElement, Integer> defaultsBySwitch = new IdentityHashMap<>();
        for (PsiElement clause : elementsOfType(file, MondTypes.CASE_CLAUSE)) {
            PsiElement switchStatement = nearestAncestorOfType(clause, MondTypes.SWITCH_STATEMENT);
            if (switchStatement == null) continue;
            boolean isDefault = true;
            StringBuilder label = new StringBuilder();
            for (PsiElement child : PsiTreeUtil.findChildrenOfType(clause, PsiElement.class)) {
                var type = child.getNode().getElementType();
                if (type == MondTypes.CASE) {
                    isDefault = false;
                } else if (CASE_LITERALS.contains(type)) {
                    label.append(child.getText());
                }
            }
            if (isDefault) {
                int count = defaultsBySwitch.merge(switchStatement, 1, Integer::sum);
                if (count > 1) diagnostics.add(MondDiagnostics.duplicateDefault(clause));
                continue;
            }
            String key = label.toString();
            if (key.isEmpty()) continue;
            Map<String, PsiElement> cases = casesBySwitch.computeIfAbsent(switchStatement,
                    ignored -> new LinkedHashMap<>());
            if (cases.containsKey(key)) {
                diagnostics.add(MondDiagnostics.duplicateCase(clause, key));
            } else {
                cases.put(key, clause);
            }
        }
        Map<PsiElement, List<PsiElement>> armsByParent = new LinkedHashMap<>();
        for (PsiElement arm : elementsOfType(file, MondTypes.SWITCH_ARM)) {
            armsByParent.computeIfAbsent(arm.getParent(), ignored -> new ArrayList<>()).add(arm);
        }
        for (Map.Entry<PsiElement, List<PsiElement>> entry : armsByParent.entrySet()) {
            List<PsiElement> arms = entry.getValue();
            int discardIndex = -1;
            for (int i = 0; i < arms.size(); i++) {
                PsiElement arm = arms.get(i);
                String armText = arm.getText();
                int arrow = armText.indexOf("=>");
                String head = arrow < 0 ? armText.trim() : armText.substring(0, arrow).trim();
                boolean discard = head.equals("_") || head.startsWith("_ ");
                if (discard) {
                    if (!head.equals("_")) diagnostics.add(MondDiagnostics.discardWithGuard(arm));
                    if (discardIndex >= 0 || i != arms.size() - 1) {
                        diagnostics.add(MondDiagnostics.switchArmAfterDiscard(arm));
                    }
                    discardIndex = i;
                } else if (discardIndex >= 0) {
                    diagnostics.add(MondDiagnostics.switchArmAfterDiscard(arm));
                }
            }
            if (discardIndex < 0 && !arms.isEmpty()) {
                diagnostics.add(MondDiagnostics.switchExprMissingDiscard(entry.getKey()));
            }
        }
    }

    private static void collectControlFlowChecks(@NotNull PsiFile file, @NotNull List<Diagnostic> diagnostics) {
        for (PsiElement element : PsiTreeUtil.findChildrenOfType(file, PsiElement.class)) {
            var type = element.getNode().getElementType();
            if (BREAK_TYPES.contains(type) && !hasAncestorOfType(element, LOOP_TYPES)) {
                diagnostics.add(MondDiagnostics.unresolvedJump(element, element.getText()));
            }
            if (type == MondTypes.CONTINUE && !hasAncestorOfType(element, CONTINUE_TYPES)) {
                diagnostics.add(MondDiagnostics.unresolvedJump(element, element.getText()));
            }
            if (type == MondTypes.YIELD && !hasAncestorOfType(element, SEQ_TYPES)) {
                diagnostics.add(MondDiagnostics.yieldInFunction(element));
            }
            if (type == MondTypes.FOR_STATEMENT) {
                PsiElement firstSemicolon = elementOfType(element, MondTypes.SEMICOLON);
                int limit = firstSemicolon == null || firstSemicolon.getTextRange() == null
                        ? element.getTextRange().getEndOffset()
                        : firstSemicolon.getTextRange().getStartOffset();
                for (PsiElement child : PsiTreeUtil.findChildrenOfType(element, PsiElement.class)) {
                    if (child.getTextRange() == null || child.getTextRange().getStartOffset() >= limit) break;
                    if (BAD_FOR_INIT_TYPES.contains(child.getNode().getElementType())) {
                        diagnostics.add(MondDiagnostics.badForInitializer(child));
                        break;
                    }
                }
            }
        }
    }

    private static void collectDestructuringChecks(@NotNull PsiFile file, @NotNull List<Diagnostic> diagnostics) {
        for (PsiElement destructuring : elementsOfType(file, MondTypes.ARRAY_DESTRUCTURING)) {
            int slices = 0;
            for (PsiElement child : PsiTreeUtil.findChildrenOfType(destructuring, PsiElement.class)) {
                if (child.getNode().getElementType() == MondTypes.ELLIPSIS) slices++;
            }
            if (slices > 1) diagnostics.add(MondDiagnostics.multipleDestructSlices(destructuring));
        }
    }

    private static void collectDecoratorChecks(@NotNull PsiFile file, @NotNull List<Diagnostic> diagnostics) {
        for (PsiElement decorator : PsiTreeUtil.findChildrenOfType(file, PsiElement.class)) {
            if (decorator.getNode().getElementType() != MondTypes.DECORATOR) continue;
            PsiElement statement = decorator.getParent();
            if (statement == null || statement.getNode().getElementType() != MondTypes.DECORATOR_STATEMENT) continue;
            boolean valid = false;
            for (PsiElement child : statement.getChildren()) {
                var type = child.getNode().getElementType();
                if (type == MondTypes.VAR_DECLARATION || type == MondTypes.CONST_DECLARATION
                        || type == MondTypes.FUNCTION_DECLARATION || type == MondTypes.SEQ_DECLARATION) {
                    valid = true;
                    break;
                }
            }
            if (!valid) diagnostics.add(MondDiagnostics.invalidDecoratorTarget(decorator));
        }
    }

    private static void collectUdoChecks(@NotNull PsiFile file, @NotNull List<Diagnostic> diagnostics) {
        for (PsiElement udo : elementsOfType(file, MondTypes.UDO_DECLARATION)) {
            List<PsiElement> parameters = elementsOfType(udo, MondTypes.PARAMETER);
            if (parameters.size() != 1 && parameters.size() != 2) {
                diagnostics.add(MondDiagnostics.udoArity(udo));
            }
            for (PsiElement parameter : parameters) {
                if (elementOfType(parameter, MondTypes.ELLIPSIS) != null) {
                    diagnostics.add(MondDiagnostics.udoEllipsis(parameter));
                    break;
                }
            }
            PsiElement operator = elementOfType(udo, MondTypes.UDO_OP);
            if (operator != null && BUILTIN_OPERATORS.contains(operator.getText())) {
                diagnostics.add(MondDiagnostics.builtinOperatorOverride(operator, operator.getText()));
            }
        }
    }

    private static void collectUnusedBindings(@NotNull List<Diagnostic> diagnostics,
                                              @NotNull Map<PsiElement, Integer> usages,
                                              @NotNull Map<PsiElement, String> declarationNames) {
        for (Map.Entry<PsiElement, String> entry : declarationNames.entrySet()) {
            PsiElement declaration = entry.getKey();
            String name = entry.getValue();
            if (name.startsWith("_")) continue;
            MondSymbol.Kind kind = MondModuleIndex.declarationKind(declaration);
            if (kind != MondSymbol.Kind.VAR && kind != MondSymbol.Kind.CONST
                    && kind != MondSymbol.Kind.PARAMETER && kind != MondSymbol.Kind.IMPORT_BINDING
                    && kind != MondSymbol.Kind.DESTRUCTURED_BINDING) continue;
            if (MondUtil.isTopLevelDeclaration(declaration)) continue;
            if (usages.getOrDefault(declaration, 0) == 0) {
                diagnostics.add(MondDiagnostics.unusedBinding(declaration, name));
            }
        }
    }

    private static boolean isAssignmentTarget(@NotNull PsiElement identifier) {
        PsiElement next = PsiTreeUtil.nextVisibleLeaf(identifier);
        PsiElement previous = PsiTreeUtil.prevVisibleLeaf(identifier);
        return (next != null && (ASSIGN_OPERATORS.contains(next.getNode().getElementType())
                || next.getNode().getElementType() == MondTypes.PLUS_PLUS
                || next.getNode().getElementType() == MondTypes.MINUS_MINUS))
                || (previous != null && (previous.getNode().getElementType() == MondTypes.PLUS_PLUS
                || previous.getNode().getElementType() == MondTypes.MINUS_MINUS));
    }

    private static boolean isDecoratorName(@NotNull PsiElement identifier) {
        PsiElement previous = PsiTreeUtil.prevVisibleLeaf(identifier);
        return previous != null && previous.getNode().getElementType() == MondTypes.AT
                && hasAncestorOfType(identifier, Set.of(MondTypes.DECORATOR));
    }

    private static boolean hasParameterNamed(@NotNull PsiFile file, @NotNull String name) {
        for (PsiElement element : PsiTreeUtil.findChildrenOfType(file, PsiElement.class)) {
            if (element.getNode() == null) continue;
            var type = element.getNode().getElementType();
            if (type == MondTypes.PARAMETER && name.equals(MondUtil.nameOf(element))) return true;
            if (type == MondTypes.IDENTIFIER && name.equals(element.getText()) && element.getParent() != null
                    && element.getParent().getNode() != null
                    && element.getParent().getNode().getElementType() == MondTypes.ARROW_EXPRESSION) return true;
        }
        return false;
    }

    @Nullable
    private static PsiElement nearestAncestorOfType(@NotNull PsiElement element, @NotNull IElementType type) {
        PsiElement current = element.getParent();
        while (current != null) {
            if (current.getNode() != null && current.getNode().getElementType() == type) return current;
            current = current.getParent();
        }
        return null;
    }

    private static boolean hasAncestorOfType(@NotNull PsiElement element, @NotNull Set<IElementType> types) {
        PsiElement current = element.getParent();
        while (current != null) {
            if (current.getNode() != null && types.contains(current.getNode().getElementType())) return true;
            current = current.getParent();
        }
        return false;
    }

    private static List<PsiElement> elementsOfType(@NotNull PsiElement root, @NotNull IElementType type) {
        List<PsiElement> result = new ArrayList<>();
        for (PsiElement element : PsiTreeUtil.findChildrenOfType(root, PsiElement.class)) {
            if (element.getNode().getElementType() == type) result.add(element);
        }
        return result;
    }

    @Nullable
    private static PsiElement elementOfType(@NotNull PsiElement root, @NotNull IElementType type) {
        for (PsiElement element : PsiTreeUtil.findChildrenOfType(root, PsiElement.class)) {
            if (element.getNode().getElementType() == type) return element;
        }
        return null;
    }
}
