package cool.nofish.mondlanguage;

import com.intellij.patterns.PlatformPatterns;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiReference;
import com.intellij.psi.PsiReferenceContributor;
import com.intellij.psi.PsiReferenceProvider;
import com.intellij.psi.PsiReferenceRegistrar;
import com.intellij.util.ProcessingContext;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

public class MondReferenceContributor extends PsiReferenceContributor {
    @Override
    public void registerReferenceProviders(@NotNull PsiReferenceRegistrar registrar) {
        registrar.registerReferenceProvider(PlatformPatterns.psiElement(), new PsiReferenceProvider() {
            @Override
            public PsiReference @NotNull [] getReferencesByElement(@NotNull PsiElement element,
                                                                    @NotNull ProcessingContext context) {
                var type = element.getNode() == null ? null : element.getNode().getElementType();
                if (type == MondTypes.IDENTIFIER) return identifierReferences(element);
                if (type == MondTypes.STRING) return stringReferences(element);
                return PsiReference.EMPTY_ARRAY;
            }
        });
    }

    private static PsiReference @NotNull [] identifierReferences(@NotNull PsiElement element) {
        if (MondUtil.isDeclarationName(element) || MondUtil.isImportSourceName(element)) {
            return PsiReference.EMPTY_ARRAY;
        }
        if (MondUtil.isModuleName(element)) {
            return new PsiReference[]{MondReference.module(element, MondModuleIndex.moduleName(element))};
        }
        if (MondUtil.isMemberAccess(element)) {
            return new PsiReference[]{MondReference.qualified(element, element.getText())};
        }
        return new PsiReference[]{MondReference.symbol(element, element.getText())};
    }

    private static PsiReference @NotNull [] stringReferences(@NotNull PsiElement element) {
        String name = MondModuleIndex.normalizeModuleName(element.getText());
        PsiElement parent = element.getParent();
        if (parent != null && parent.getNode().getElementType() == MondTypes.MODULE_REFERENCE) {
            return new PsiReference[]{MondReference.module(element, name)};
        }
        if (MondUtil.isRequireArgument(element)) {
            return new PsiReference[]{MondReference.require(element, name)};
        }
        return PsiReference.EMPTY_ARRAY;
    }
}
