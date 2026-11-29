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
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;

public final class MondScopeResolver {
    private static final Key<CachedValue<List<MondSymbol>>> DECLARATIONS_KEY = new Key<>("mond.scope.declarations");
    private static final Set<IElementType> SCOPE_TYPES = Set.of(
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
    );

    private MondScopeResolver() {
    }

    @NotNull
    public static List<MondSymbol> resolve(@NotNull PsiElement context, @NotNull String name) {
        MondProjectSettings settings = MondUtil.settings(context.getProject());
        int useSite = sourceOrder(context);
        Map<String, MondSymbol> result = new LinkedHashMap<>();
        for (PsiElement scope = scopeOf(context); scope != null; scope = scopeOf(scope.getParent())) {
            for (MondSymbol symbol : declarationsInScope(scope)) {
                if (symbol.sourceOrder() <= useSite && name.equals(symbol.name())) {
                    result.putIfAbsent(name, applySettings(symbol, settings));
                }
            }
        }
        PsiFile file = context.getContainingFile();
        if (file != null) {
            for (MondSymbol symbol : MondModuleIndex.importBindings(file)) {
                if (name.equals(symbol.name())) result.putIfAbsent(name, symbol);
            }
        }
        if (name.startsWith("op_") || MondUtil.builtins(context.getProject()).contains(name)
                || MondUtil.constants().contains(name) || settings.isUseImplicitGlobals()) {
            result.putIfAbsent(name, MondSymbol.builtin(name));
        }
        return List.copyOf(result.values());
    }

    @NotNull
    public static List<MondSymbol> visibleSymbols(@NotNull PsiElement context) {
        MondProjectSettings settings = MondUtil.settings(context.getProject());
        int useSite = sourceOrder(context);
        Map<String, MondSymbol> result = new LinkedHashMap<>();
        for (PsiElement scope = scopeOf(context); scope != null; scope = scopeOf(scope.getParent())) {
            for (MondSymbol symbol : declarationsInScope(scope)) {
                if (symbol.sourceOrder() <= useSite) {
                    result.putIfAbsent(symbol.name(), applySettings(symbol, settings));
                }
            }
        }
        PsiFile file = context.getContainingFile();
        if (file != null) {
            for (MondSymbol symbol : MondModuleIndex.importBindings(file)) result.putIfAbsent(symbol.name(), symbol);
        }
        for (String name : MondUtil.builtins(context.getProject())) result.putIfAbsent(name, MondSymbol.builtin(name));
        for (String name : MondUtil.constants()) result.putIfAbsent(name, MondSymbol.builtin(name));
        return List.copyOf(result.values());
    }

    @NotNull
    public static List<MondSymbol> declarationsInScope(@NotNull PsiElement scope) {
        return CachedValuesManager.getManager(scope.getProject()).getCachedValue(scope, DECLARATIONS_KEY, () -> {
            List<MondSymbol> result = new ArrayList<>();
            if (scope.getNode() != null && scope.getNode().getElementType() == MondTypes.ARROW_EXPRESSION) {
                for (com.intellij.lang.ASTNode child : scope.getNode().getChildren(null)) {
                    if (child.getElementType() == MondTypes.IDENTIFIER) {
                        result.add(MondSymbol.of(child.getPsi(), MondSymbol.Kind.PARAMETER, false));
                    }
                }
            }
            for (PsiElement declaration : PsiTreeUtil.findChildrenOfType(scope, PsiElement.class)) {
                if (!MondUtil.isDeclaration(declaration)) continue;
                PsiElement owner = scopeOf(declaration.getParent());
                boolean included = scope == owner || isParameterOf(scope, owner, declaration);
                if (!included) continue;
                result.add(MondSymbol.of(declaration, MondModuleIndex.declarationKind(declaration),
                        owner instanceof PsiFile));
            }
            return CachedValueProvider.Result.create(List.copyOf(result),
                    PsiModificationTracker.getInstance(scope.getProject()),
                    MondUtil.settings(scope.getProject()));
        }, false);
    }

    @NotNull
    private static MondSymbol applySettings(@NotNull MondSymbol symbol, @NotNull MondProjectSettings settings) {
        if (!settings.isMakeRootDeclarationsGlobal()) return symbol;
        PsiElement declaration = symbol.declaration();
        if (declaration == null) return symbol;
        if (scopeOf(declaration.getParent()) instanceof PsiFile) {
            return symbol.withFlags(true, true, symbol.argument());
        }
        return symbol;
    }

    private static int sourceOrder(@NotNull PsiElement element) {
        return element.getTextRange() == null ? Integer.MAX_VALUE : element.getTextRange().getStartOffset();
    }

    private static boolean isParameterOf(@NotNull PsiElement scope, @Nullable PsiElement owner,
                                         @NotNull PsiElement declaration) {
        if (owner == null || owner.getNode().getElementType() != MondTypes.PARAMETER_LIST) return false;
        var type = scope.getNode().getElementType();
        return type == MondTypes.FUNCTION_DECLARATION || type == MondTypes.FUNCTION_EXPRESSION
                || type == MondTypes.SEQ_DECLARATION || type == MondTypes.SEQ_EXPRESSION
                || type == MondTypes.UDO_DECLARATION || type == MondTypes.ARROW_EXPRESSION
                || type == MondTypes.OBJECT_ENTRY;
    }

    @Nullable
    public static PsiElement scopeOf(@Nullable PsiElement element) {
        PsiElement current = element;
        while (current != null) {
            if (current instanceof PsiFile) return current;
            if (current.getNode() != null && SCOPE_TYPES.contains(current.getNode().getElementType())) return current;
            current = current.getParent();
        }
        return null;
    }
}
