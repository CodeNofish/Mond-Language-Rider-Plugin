package cool.nofish.mondlanguage;

import com.intellij.openapi.util.TextRange;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiElementResolveResult;
import com.intellij.psi.PsiPolyVariantReferenceBase;
import com.intellij.psi.ResolveResult;
import com.intellij.codeInsight.lookup.LookupElementBuilder;
import org.jetbrains.annotations.NotNull;

import java.util.ArrayList;
import java.util.List;

public class MondReference extends PsiPolyVariantReferenceBase<PsiElement> {
    private final String name;

    public MondReference(@NotNull PsiElement element, @NotNull TextRange range, @NotNull String name) {
        super(element, range);
        this.name = name;
    }

    @Override
    public ResolveResult @NotNull [] multiResolve(boolean incompleteCode) {
        List<PsiElement> declarations = MondUtil.findDeclarations(getElement(), name);
        List<ResolveResult> results = new ArrayList<>(declarations.size());
        for (PsiElement declaration : declarations) results.add(new PsiElementResolveResult(declaration));
        return results.toArray(ResolveResult.EMPTY_ARRAY);
    }

    @Override
    public Object @NotNull [] getVariants() {
        List<Object> variants = new ArrayList<>();
        PsiElement context = getElement();
        for (PsiElement declaration : MondUtil.findDeclarations(context, name)) {
            variants.add(LookupElementBuilder.create(declaration, MondUtil.nameOf(declaration) == null
                    ? name : MondUtil.nameOf(declaration)));
        }
        return variants.toArray();
    }
}
