package cool.nofish.mondlanguage;

import com.intellij.codeInsight.lookup.LookupElementBuilder;
import com.intellij.openapi.util.TextRange;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiElementResolveResult;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiPolyVariantReferenceBase;
import com.intellij.psi.ResolveResult;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Set;

public class MondReference extends PsiPolyVariantReferenceBase<PsiElement> {
    public enum Kind { SYMBOL, MODULE, QUALIFIED, REQUIRE }

    private final String name;
    private final Kind kind;

    public MondReference(@NotNull PsiElement element, @NotNull TextRange range,
                         @NotNull String name, @NotNull Kind kind) {
        super(element, range);
        this.name = name;
        this.kind = kind;
    }

    @NotNull
    public static MondReference symbol(@NotNull PsiElement element, @NotNull String name) {
        return new MondReference(element, TextRange.from(0, element.getTextLength()), name, Kind.SYMBOL);
    }

    @NotNull
    public static MondReference module(@NotNull PsiElement element, @NotNull String name) {
        return new MondReference(element, textRange(element), name, Kind.MODULE);
    }

    @NotNull
    public static MondReference require(@NotNull PsiElement element, @NotNull String name) {
        return new MondReference(element, textRange(element), name, Kind.REQUIRE);
    }

    @NotNull
    public static MondReference qualified(@NotNull PsiElement element, @NotNull String name) {
        return new MondReference(element, TextRange.from(0, element.getTextLength()), name, Kind.QUALIFIED);
    }

    @Override
    public ResolveResult @NotNull [] multiResolve(boolean incompleteCode) {
        List<PsiElement> targets = kind == Kind.MODULE || kind == Kind.REQUIRE
                ? resolveModules()
                : kind == Kind.QUALIFIED ? resolveQualified() : resolveSymbols();
        List<ResolveResult> results = new ArrayList<>(targets.size());
        for (PsiElement target : targets) results.add(new PsiElementResolveResult(target));
        return results.toArray(ResolveResult.EMPTY_ARRAY);
    }

    @Override
    public Object @NotNull [] getVariants() {
        Set<String> names = new LinkedHashSet<>();
        if (kind == Kind.MODULE || kind == Kind.REQUIRE) {
            for (PsiFile file : MondModuleIndex.listModules(getElement())) {
                names.add(file.getName());
            }
            return names.stream().map(name -> LookupElementBuilder.create(name).withTypeText("module", true)).toArray();
        }
        if (kind == Kind.QUALIFIED) {
            String qualifier = qualifierName(getElement());
            if (qualifier != null) {
                for (MondSymbol symbol : MondScopeResolver.resolve(getElement(), qualifier)) {
                    if (symbol.kind() == MondSymbol.Kind.MODULE && symbol.target() instanceof PsiFile module) {
                        for (MondSymbol exported : MondModuleIndex.exportedSymbols(module)) names.add(exported.name());
                    }
                }
            }
            if (!names.isEmpty()) {
                return names.stream().map(name -> LookupElementBuilder.create(name)
                        .withIcon(MondIcons.FUNCTION).withTypeText("export", true)).toArray();
            }
        }
        for (MondSymbol symbol : MondScopeResolver.visibleSymbols(getElement())) {
            names.add(symbol.name());
        }
        return names.stream().map(name -> LookupElementBuilder.create(name)
                .withIcon(MondIcons.VARIABLE).withTypeText("symbol", true)).toArray();
    }

    @Override
    public PsiElement handleElementRename(@NotNull String newElementName) {
        PsiElement element = getElement();
        PsiElement replacement = element.getNode().getElementType() == MondTypes.STRING
                ? MondElementFactory.createString(element.getProject(), newElementName)
                : MondElementFactory.createIdentifier(element.getProject(), newElementName);
        if (replacement != null) element.replace(replacement);
        return element;
    }

    @NotNull
    private List<PsiElement> resolveModules() {
        return new ArrayList<>(MondModuleIndex.resolveModule(getElement(), name));
    }

    @NotNull
    private List<PsiElement> resolveSymbols() {
        List<PsiElement> result = new ArrayList<>();
        for (MondSymbol symbol : MondScopeResolver.resolve(getElement(), name)) {
            PsiElement target = symbol.navigationElement();
            if (target != null && symbol.kind() != MondSymbol.Kind.BUILTIN) result.add(target);
        }
        return result;
    }

    @NotNull
    private List<PsiElement> resolveQualified() {
        String qualifier = qualifierName(getElement());
        if (qualifier == null) return List.of();
        List<PsiElement> result = new ArrayList<>();
        for (MondSymbol symbol : MondScopeResolver.resolve(getElement(), qualifier)) {
            if (symbol.kind() != MondSymbol.Kind.MODULE || !(symbol.target() instanceof PsiFile module)) continue;
            for (MondSymbol exported : MondModuleIndex.exportedSymbols(module)) {
                if (!name.equals(exported.name())) continue;
                PsiElement target = exported.navigationElement();
                if (target != null) result.add(target);
            }
        }
        return result;
    }

    @Nullable
    private static String qualifierName(@NotNull PsiElement element) {
        PsiElement dot = PsiTreeUtil.prevVisibleLeaf(element);
        if (dot == null || dot.getNode().getElementType() != MondTypes.DOT) return null;
        PsiElement qualifier = PsiTreeUtil.prevVisibleLeaf(dot);
        if (qualifier == null) return null;
        var type = qualifier.getNode().getElementType();
        if (type != MondTypes.IDENTIFIER && type != MondTypes.STRING) return null;
        return MondModuleIndex.normalizeModuleName(qualifier.getText());
    }

    @NotNull
    private static TextRange textRange(@NotNull PsiElement element) {
        int length = element.getTextLength();
        return element.getNode().getElementType() == MondTypes.STRING && length >= 2
                ? TextRange.create(1, length - 1)
                : TextRange.from(0, length);
    }
}
