package cool.nofish.mondlanguage;

import com.intellij.openapi.util.TextRange;
import com.intellij.patterns.PlatformPatterns;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiReference;
import com.intellij.psi.PsiReferenceContributor;
import com.intellij.psi.PsiReferenceProvider;
import com.intellij.psi.PsiReferenceRegistrar;
import com.intellij.psi.util.PsiTreeUtil;
import com.intellij.util.ProcessingContext;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

public class MondReferenceContributor extends PsiReferenceContributor {
    @Override
    public void registerReferenceProviders(@NotNull PsiReferenceRegistrar registrar) {
        registrar.registerReferenceProvider(
                PlatformPatterns.psiElement(MondTypes.IDENTIFIER),
                new PsiReferenceProvider() {
                    @Override
                    public PsiReference @NotNull [] getReferencesByElement(@NotNull PsiElement element,
                                                                            @NotNull ProcessingContext context) {
                        if (isDeclarationName(element) || isMemberAccess(element) || isModuleName(element)) {
                            return PsiReference.EMPTY_ARRAY;
                        }
                        return new PsiReference[]{new MondReference(
                                element, TextRange.from(0, element.getTextLength()), element.getText())};
                    }
                });
    }

    private static boolean isDeclarationName(@NotNull PsiElement element) {
        PsiElement parent = element.getParent();
        return parent != null && MondUtil.isDeclaration(parent);
    }

    private static boolean isMemberAccess(@NotNull PsiElement element) {
        PsiElement previous = PsiTreeUtil.prevVisibleLeaf(element);
        return previous != null && previous.getNode().getElementType() == MondTypes.DOT;
    }

    private static boolean isModuleName(@NotNull PsiElement element) {
        PsiElement parent = element.getParent();
        return parent != null && parent.getNode().getElementType() == MondTypes.MODULE_REFERENCE;
    }
}
