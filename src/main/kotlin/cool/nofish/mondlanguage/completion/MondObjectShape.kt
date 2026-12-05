package cool.nofish.mondlanguage.completion

import com.intellij.openapi.util.Key
import com.intellij.psi.PsiComment
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiWhiteSpace
import com.intellij.psi.util.CachedValue
import com.intellij.psi.util.CachedValueProvider
import com.intellij.psi.util.CachedValuesManager
import com.intellij.psi.util.PsiModificationTracker
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.MondModuleIndex
import cool.nofish.mondlanguage.MondScopeResolver
import cool.nofish.mondlanguage.MondSymbol
import cool.nofish.mondlanguage.MondUtil
import cool.nofish.mondlanguage.psi.MondArrowExpression
import cool.nofish.mondlanguage.psi.MondConstBinding
import cool.nofish.mondlanguage.psi.MondDecorator
import cool.nofish.mondlanguage.psi.MondExpressionStatement
import cool.nofish.mondlanguage.psi.MondFunctionExpression
import cool.nofish.mondlanguage.psi.MondObjectEntry
import cool.nofish.mondlanguage.psi.MondObjectInitializer
import cool.nofish.mondlanguage.psi.MondReturnStatement
import cool.nofish.mondlanguage.psi.MondTypes
import cool.nofish.mondlanguage.psi.MondVarBinding

/**
 * Best-effort shape of a value, used for `obj.` member completion and resolution.
 *
 * <p>Mond is dynamically typed, so only what is written in the current file is followed: object literals,
 * variables initialised from other objects, prototypes attached with `setPrototype` /
 * `setPrototypeAndLock`, factory functions and `__call` objects. Recursion is bounded and
 * cycle-safe; anything else degrades to the universal value members instead of guessing.
 */
object MondObjectShape {
    /**
     * Fields of the value together with the element to navigate to. [fields] is derived from the
     * keys, so completion and go-to-declaration always agree on the same set.
     */
    class Shape(
        private val declarationsValue: Map<String, PsiElement>,
        private val kindValue: MondLibrarySymbols.ValueKind
    ) {
        fun declarations(): Map<String, PsiElement> = declarationsValue
        fun kind(): MondLibrarySymbols.ValueKind = kindValue
        fun fields(): Set<String> = declarationsValue.keys

        companion object {
            @JvmStatic
            fun empty(kind: MondLibrarySymbols.ValueKind): Shape = Shape(emptyMap(), kind)
        }

        override fun equals(other: Any?): Boolean {
            if (this === other) return true
            if (other !is Shape) return false
            return declarationsValue == other.declarationsValue && kindValue == other.kindValue
        }

        override fun hashCode(): Int {
            var result = declarationsValue.hashCode()
            result = 31 * result + kindValue.hashCode()
            return result
        }

        override fun toString(): String = "Shape[declarations=$declarationsValue, kind=$kindValue]"
    }

    private val SHAPE_KEY = Key<CachedValue<Shape>>("mond.objectShape")
    private val PROTOTYPE_METHODS = setOf("setPrototype", "setPrototypeAndLock")

    private fun maxDepth(element: PsiElement): Int =
        MondUtil.settings(element.project).getMemberInferenceDepth()

    @JvmStatic
    fun of(qualifier: PsiElement?): Shape {
        if (qualifier == null || qualifier.node == null) {
            return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)
        }
        return shapeOfLeaf(qualifier, 0)
    }

    private fun shapeOfLeaf(leaf: PsiElement, depth: Int): Shape {
        val type = leaf.node?.elementType ?: return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)
        if (type == MondTypes.NUMBER) return Shape.empty(MondLibrarySymbols.ValueKind.NUMBER)
        if (type == MondTypes.STRING) return Shape.empty(MondLibrarySymbols.ValueKind.STRING)
        if (type == MondTypes.TRUE || type == MondTypes.FALSE) {
            return Shape.empty(MondLibrarySymbols.ValueKind.BOOL)
        }
        if (type != MondTypes.IDENTIFIER || depth > maxDepth(leaf)) {
            return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)
        }

        val declarations = LinkedHashMap<String, PsiElement>()
        var kind = MondLibrarySymbols.ValueKind.UNKNOWN
        for (symbol in MondScopeResolver.resolve(leaf, leaf.text)) {
            val shape = when (symbol.kind()) {
                MondSymbol.Kind.VAR, MondSymbol.Kind.CONST ->
                    shapeOfDeclaration(symbol.target(), depth + 1, LinkedHashSet<PsiElement>())
                MondSymbol.Kind.FUNCTION, MondSymbol.Kind.SEQ, MondSymbol.Kind.UDO ->
                    Shape.empty(MondLibrarySymbols.ValueKind.FUNCTION)
                MondSymbol.Kind.MODULE -> Shape.empty(MondLibrarySymbols.ValueKind.OBJECT)
                MondSymbol.Kind.BUILTIN -> if (MondLibrarySymbols.isNamespace(leaf.text)) {
                    Shape.empty(MondLibrarySymbols.ValueKind.OBJECT)
                } else {
                    Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)
                }
                else -> Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)
            }
            merge(declarations, shape)
            kind = merge(kind, shape.kind())
        }
        return Shape(declarations, kind)
    }

    private fun shapeOfDeclaration(declaration: PsiElement?, depth: Int, visited: MutableSet<PsiElement>): Shape {
        if (declaration == null || depth > maxDepth(declaration) || !visited.add(declaration)) {
            return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)
        }
        val node = declaration.node ?: return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)
        val type = node.elementType
        if (type == MondTypes.FUNCTION_DECLARATION || type == MondTypes.SEQ_DECLARATION
                || type == MondTypes.UDO_DECLARATION) {
            return Shape.empty(MondLibrarySymbols.ValueKind.FUNCTION)
        }
        val provider = CachedValueProvider<Shape> {
            CachedValueProvider.Result.create(
                computeShapeOfDeclaration(declaration, depth, visited),
                PsiModificationTracker.MODIFICATION_COUNT
            )
        }
        return CachedValuesManager.getManager(declaration.project)
            .getCachedValue(declaration, SHAPE_KEY, provider, false)
    }

    private fun computeShapeOfDeclaration(
        declaration: PsiElement,
        depth: Int,
        visited: MutableSet<PsiElement>
    ): Shape {
        val initializer = initializerOf(declaration) ?: return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)
        val base = shapeOfInitializer(initializer, depth, visited)
        if (base.kind() != MondLibrarySymbols.ValueKind.OBJECT) return base

        val declarations = LinkedHashMap<String, PsiElement>(base.declarations())
        prototypeFields(declaration, depth, visited, declarations)
        return Shape(declarations, MondLibrarySymbols.ValueKind.OBJECT)
    }

    private fun initializerOf(declaration: PsiElement): PsiElement? {
        if (declaration is MondVarBinding) return declaration.getExpression()
        if (declaration is MondConstBinding) return declaration.getExpression()
        return null
    }

    private fun shapeOfInitializer(expression: PsiElement?, depth: Int, visited: MutableSet<PsiElement>): Shape {
        if (expression == null || expression.node == null) {
            return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)
        }
        val leaves = visibleLeaves(expression)
        if (leaves.isEmpty()) return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)

        val first = leaves[0].node?.elementType ?: return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)
        val objectInitializer = PsiTreeUtil.findChildOfType(expression, MondObjectInitializer::class.java)
        if (first == MondTypes.LBRACE && objectInitializer != null) {
            return Shape(declarationsOf(objectInitializer), MondLibrarySymbols.ValueKind.OBJECT)
        }
        if (first == MondTypes.LBRACKET) return Shape.empty(MondLibrarySymbols.ValueKind.ARRAY)
        if (first == MondTypes.NUMBER) return Shape.empty(MondLibrarySymbols.ValueKind.NUMBER)
        if (first == MondTypes.STRING) return Shape.empty(MondLibrarySymbols.ValueKind.STRING)
        if (first == MondTypes.TRUE || first == MondTypes.FALSE) {
            return Shape.empty(MondLibrarySymbols.ValueKind.BOOL)
        }
        if (PsiTreeUtil.findChildOfType(expression, MondFunctionExpression::class.java) != null
                || PsiTreeUtil.findChildOfType(expression, MondArrowExpression::class.java) != null) {
            return Shape.empty(MondLibrarySymbols.ValueKind.FUNCTION)
        }
        if (first == MondTypes.IDENTIFIER && leaves.size >= 2
                && leaves[1].node?.elementType == MondTypes.LPAREN) {
            return shapeOfCall(expression, leaves[0].text, depth, visited)
        }
        if (first == MondTypes.IDENTIFIER && leaves.size == 1) {
            return shapeOfLeaf(leaves[0], depth + 1)
        }
        return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN)
    }

    /** Shape returned by a factory function or by an object that defines `__call`. */
    private fun shapeOfCall(expression: PsiElement, callee: String, depth: Int, visited: MutableSet<PsiElement>): Shape {
        val declarations = LinkedHashMap<String, PsiElement>()
        var kind = MondLibrarySymbols.ValueKind.UNKNOWN
        for (symbol in MondScopeResolver.resolve(expression, callee)) {
            val target = symbol.target() ?: continue
            if (target.node == null) continue
            if (target.node?.elementType == MondTypes.FUNCTION_DECLARATION) {
                val shape = returnShape(target, depth + 1, visited)
                merge(declarations, shape)
                kind = merge(kind, shape.kind())
                continue
            }
            val initializer = initializerOf(target) ?: continue
            val objectInitializer = PsiTreeUtil.findChildOfType(initializer, MondObjectInitializer::class.java)
                    ?: continue
            for (entry in objectInitializer.objectEntryList) {
                val keyLeaf = keyLeafOf(entry) ?: continue
                if (keyText(keyLeaf) != "__call") continue
                val shape = returnShape(entry, depth + 1, visited)
                merge(declarations, shape)
                kind = merge(kind, shape.kind())
            }
        }
        if (declarations.isEmpty()) return Shape.empty(kind)
        return Shape(declarations, MondLibrarySymbols.ValueKind.OBJECT)
    }

    private fun returnShape(owner: PsiElement, depth: Int, visited: MutableSet<PsiElement>): Shape {
        val declarations = LinkedHashMap<String, PsiElement>()
        var kind = MondLibrarySymbols.ValueKind.UNKNOWN
        for (statement in PsiTreeUtil.findChildrenOfType(owner, MondReturnStatement::class.java)) {
            val shape = shapeOfInitializer(statement.getExpression(), depth + 1, visited)
            merge(declarations, shape)
            kind = merge(kind, shape.kind())
        }
        if (declarations.isEmpty()) return Shape.empty(kind)
        return Shape(declarations, MondLibrarySymbols.ValueKind.OBJECT)
    }

    private fun declarationsOf(initializer: MondObjectInitializer): Map<String, PsiElement> {
        val declarations = LinkedHashMap<String, PsiElement>()
        for (entry in initializer.objectEntryList) {
            val keyLeaf = keyLeafOf(entry) ?: continue
            declarations.putIfAbsent(keyText(keyLeaf), keyLeaf)
        }
        return declarations
    }

    /**
     * Fields merged in through `obj.setPrototype(proto)` / `obj.setPrototypeAndLock({...})`
     * statements in the same scope.
     */
    private fun prototypeFields(
        declaration: PsiElement,
        depth: Int,
        visited: MutableSet<PsiElement>,
        declarations: MutableMap<String, PsiElement>
    ) {
        val name = MondUtil.nameOf(declaration) ?: return
        if (depth > maxDepth(declaration)) return
        val scope = MondScopeResolver.scopeOf(declaration.parent) ?: return
        val declarationOffset = declaration.textRange?.startOffset ?: -1
        for (statement in PsiTreeUtil.findChildrenOfType(scope, MondExpressionStatement::class.java)) {
            if (!sameScope(statement, scope)) continue
            val range = statement.textRange
            if (declarationOffset >= 0 && range != null && range.startOffset < declarationOffset) continue
            val leaves = visibleLeaves(statement)
            if (leaves.size < 6) continue
            if (leaves[0].node?.elementType != MondTypes.IDENTIFIER || name != leaves[0].text) continue
            if (leaves[1].node?.elementType != MondTypes.DOT
                    || leaves[2].node?.elementType != MondTypes.IDENTIFIER
                    || !PROTOTYPE_METHODS.contains(leaves[2].text)) {
                continue
            }
            val objectInitializer = PsiTreeUtil.findChildOfType(statement, MondObjectInitializer::class.java)
            if (objectInitializer != null) {
                declarations.putAll(declarationsOf(objectInitializer))
                continue
            }
            if (leaves.size >= 7 && leaves[4].node?.elementType == MondTypes.IDENTIFIER
                    && leaves[5].node?.elementType == MondTypes.RPAREN) {
                merge(declarations, shapeOfLeaf(leaves[4], depth + 1))
            }
        }
    }

    private fun sameScope(element: PsiElement, scope: PsiElement): Boolean {
        val owner = MondScopeResolver.scopeOf(element)
        return owner === scope || (scope is PsiFile && owner is PsiFile)
    }

    /**
     * Key token of an object entry, skipping decorators and the `fun`/`seq` prefix of method
     * shorthand entries.
     */
    private fun keyLeafOf(entry: MondObjectEntry): PsiElement? {
        val start = entry.textRange?.startOffset ?: -1
        var afterDecorators = start
        val decorators = entry.decoratorList
        if (decorators.isNotEmpty()) {
            val last = decorators[decorators.size - 1]
            if (last.textRange != null) afterDecorators = last.textRange.endOffset
        }
        for (leaf in visibleLeaves(entry)) {
            val range = leaf.textRange
            if (range == null || range.startOffset < afterDecorators) continue
            val type = leaf.node?.elementType ?: continue
            if (type == MondTypes.FUN || type == MondTypes.SEQ) continue
            if (type == MondTypes.IDENTIFIER || type == MondTypes.STRING) return leaf
            return null
        }
        return null
    }

    private fun keyText(keyLeaf: PsiElement): String =
        if (keyLeaf.node?.elementType == MondTypes.STRING) {
            MondModuleIndex.normalizeModuleName(keyLeaf.text)
        } else {
            keyLeaf.text
        }

    /**
     * Visible leaves of an element in document order, whitespace and comments excluded. The completion
     * grammar flattens postfix expressions, so token walking is the only reliable way to inspect them.
     */
    private fun visibleLeaves(root: PsiElement): List<PsiElement> {
        val result = ArrayList<PsiElement>()
        collectLeaves(root, result)
        return result
    }

    private fun collectLeaves(element: PsiElement, out: MutableList<PsiElement>) {
        var child = element.firstChild
        while (child != null) {
            if (child is PsiWhiteSpace || child is PsiComment) {
                child = child.nextSibling
                continue
            }
            if (child.firstChild == null) {
                if (child.node != null) out.add(child)
                child = child.nextSibling
                continue
            }
            collectLeaves(child, out)
            child = child.nextSibling
        }
    }

    private fun merge(target: MutableMap<String, PsiElement>, shape: Shape) {
        shape.declarations().forEach { (key, value) -> target.putIfAbsent(key, value) }
    }

    private fun merge(
        left: MondLibrarySymbols.ValueKind,
        right: MondLibrarySymbols.ValueKind
    ): MondLibrarySymbols.ValueKind {
        return if (left == MondLibrarySymbols.ValueKind.UNKNOWN) right else left
    }
}
