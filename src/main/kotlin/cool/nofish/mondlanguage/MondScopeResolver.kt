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
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull
import org.jetbrains.annotations.Nullable

object MondScopeResolver {
    private val DECLARATIONS_KEY = Key<CachedValue<List<MondSymbol>>>("mond.scope.declarations")
    private val SCOPE_TYPES = setOf(
        MondTypes.BLOCK,
        MondTypes.FUNCTION_BODY,
        MondTypes.FUNCTION_DECLARATION,
        MondTypes.FUNCTION_EXPRESSION,
        MondTypes.SEQ_DECLARATION,
        MondTypes.SEQ_EXPRESSION,
        MondTypes.UDO_DECLARATION,
        MondTypes.ARROW_EXPRESSION,
        MondTypes.OBJECT_ENTRY,
        MondTypes.PARAMETER_LIST,
        MondTypes.FOREACH_STATEMENT,
        MondTypes.FOR_STATEMENT,
        MondTypes.SWITCH_STATEMENT,
        MondTypes.CASE_CLAUSE,
        MondTypes.SWITCH_ARM
    )

    @JvmStatic
    @NotNull
    fun resolve(@NotNull context: PsiElement, @NotNull name: String): List<MondSymbol> {
        val settings = MondUtil.settings(context.project)
        val useSite = sourceOrder(context)
        val result = LinkedHashMap<String, MondSymbol>()
        var scope = scopeOf(context)
        while (scope != null) {
            for (symbol in declarationsInScope(scope)) {
                if (symbol.sourceOrder() <= useSite && name == symbol.name()) {
                    result.getOrPut(name) { applySettings(symbol, settings) }
                }
            }
            scope = scopeOf(scope.parent)
        }
        val file = context.containingFile
        if (file != null) {
            for (symbol in MondModuleIndex.importBindings(file)) {
                if (name == symbol.name()) result.getOrPut(name) { symbol }
            }
        }
        if (name.startsWith("op_") || MondUtil.builtins(context.project).contains(name)
            || MondUtil.constants().contains(name) || settings.isUseImplicitGlobals()) {
            result.getOrPut(name) { MondSymbol.builtin(name) }
        }
        return result.values.toList()
    }

    @JvmStatic
    @NotNull
    fun visibleSymbols(@NotNull context: PsiElement): List<MondSymbol> {
        val settings = MondUtil.settings(context.project)
        val useSite = sourceOrder(context)
        val result = LinkedHashMap<String, MondSymbol>()
        var scope = scopeOf(context)
        while (scope != null) {
            for (symbol in declarationsInScope(scope)) {
                if (symbol.sourceOrder() <= useSite) {
                    result.getOrPut(symbol.name()) { applySettings(symbol, settings) }
                }
            }
            scope = scopeOf(scope.parent)
        }
        val file = context.containingFile
        if (file != null) {
            for (symbol in MondModuleIndex.importBindings(file)) {
                result.getOrPut(symbol.name()) { symbol }
            }
        }
        for (name in MondUtil.builtins(context.project)) result.getOrPut(name) { MondSymbol.builtin(name) }
        for (name in MondUtil.constants()) result.getOrPut(name) { MondSymbol.builtin(name) }
        return result.values.toList()
    }

    @JvmStatic
    @NotNull
    fun declarationsInScope(@NotNull scope: PsiElement): List<MondSymbol> =
        CachedValuesManager.getManager(scope.project).getCachedValue<List<MondSymbol>>(scope, DECLARATIONS_KEY, {
            val result = ArrayList<MondSymbol>()
            val node = scope.node
            if (node != null && node.elementType == MondTypes.ARROW_EXPRESSION) {
                for (child in node.getChildren(null)) {
                    if (child.elementType == MondTypes.IDENTIFIER) {
                        result.add(MondSymbol.of(child.psi, MondSymbol.Kind.PARAMETER, false))
                    }
                }
            }
            for (declaration in PsiTreeUtil.findChildrenOfType(scope, PsiElement::class.java)) {
                if (!MondUtil.isDeclaration(declaration)) continue
                val owner = scopeOf(declaration.parent)
                val included = scope === owner || isParameterOf(scope, owner, declaration)
                if (!included) continue
                result.add(MondSymbol.of(declaration, MondModuleIndex.declarationKind(declaration), owner is PsiFile))
            }
            CachedValueProvider.Result.create(
                result.toList(),
                PsiModificationTracker.getInstance(scope.project),
                MondUtil.settings(scope.project)
            )
        }, false)

    @NotNull
    private fun applySettings(@NotNull symbol: MondSymbol, @NotNull settings: MondProjectSettings): MondSymbol {
        if (!settings.isMakeRootDeclarationsGlobal()) return symbol
        val declaration = symbol.declaration() ?: return symbol
        if (scopeOf(declaration.parent) is PsiFile) {
            return symbol.withFlags(true, true, symbol.argument())
        }
        return symbol
    }

    private fun sourceOrder(@NotNull element: PsiElement): Int {
        val range = element.textRange
        return range?.startOffset ?: Int.MAX_VALUE
    }

    private fun isParameterOf(
        @NotNull scope: PsiElement,
        @Nullable owner: PsiElement?,
        @NotNull declaration: PsiElement
    ): Boolean {
        if (owner == null || owner.node.elementType != MondTypes.PARAMETER_LIST) return false
        val type = scope.node.elementType
        return type == MondTypes.FUNCTION_DECLARATION || type == MondTypes.FUNCTION_EXPRESSION
                || type == MondTypes.SEQ_DECLARATION || type == MondTypes.SEQ_EXPRESSION
                || type == MondTypes.UDO_DECLARATION || type == MondTypes.ARROW_EXPRESSION
                || type == MondTypes.OBJECT_ENTRY
    }

    @JvmStatic
    @Nullable
    fun scopeOf(@Nullable element: PsiElement?): PsiElement? {
        var current = element
        while (current != null) {
            if (current is PsiFile) return current
            val node = current.node
            if (node != null && SCOPE_TYPES.contains(node.elementType)) return current
            current = current.parent
        }
        return null
    }
}
