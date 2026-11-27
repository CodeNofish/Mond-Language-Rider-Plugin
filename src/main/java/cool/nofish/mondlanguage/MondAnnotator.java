package cool.nofish.mondlanguage;

import com.intellij.lang.annotation.AnnotationHolder;
import com.intellij.lang.annotation.Annotator;
import com.intellij.lang.annotation.HighlightSeverity;
import com.intellij.psi.PsiElement;
import com.intellij.psi.tree.IElementType;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

public class MondAnnotator implements Annotator {
    @Override
    public void annotate(@NotNull PsiElement element, @NotNull AnnotationHolder holder) {
        if (MondUtil.isDeclaration(element) && MondUtil.isTopLevelDeclaration(element)) {
            String name = MondUtil.nameOf(element);
            if (name != null && MondUtil.findDeclarations(element, name).stream()
                    .anyMatch(declaration -> declaration != element && MondUtil.isTopLevelDeclaration(declaration))) {
                holder.newAnnotation(HighlightSeverity.WARNING, "Duplicate declaration: '" + name + "'")
                        .range(element)
                        .create();
            }
        }

        IElementType type = element.getNode().getElementType();
        if (type == MondTypes.IMPORT_STATEMENT || type == MondTypes.FROM_IMPORT_STATEMENT) {
            PsiElement reference = findChild(element, MondTypes.MODULE_REFERENCE);
            if (reference == null) return;
            PsiElement nameElement = findChild(reference, MondTypes.IDENTIFIER);
            if (nameElement == null) return;
            String moduleName = nameElement.getText();
            if (MondUtil.resolveModule(element.getProject(), moduleName) == null) {
                holder.newAnnotation(HighlightSeverity.WARNING, "Module '" + moduleName + "' not found")
                        .range(nameElement)
                        .withFix(new MondCreateModuleQuickFix(nameElement, moduleName))
                        .create();
            }
        }
    }

    private static PsiElement findChild(@NotNull PsiElement parent, @NotNull IElementType type) {
        for (PsiElement child : parent.getChildren()) {
            if (child.getNode().getElementType() == type) return child;
        }
        return null;
    }
}
