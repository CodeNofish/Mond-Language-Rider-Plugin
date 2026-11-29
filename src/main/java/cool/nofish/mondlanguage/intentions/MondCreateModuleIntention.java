package cool.nofish.mondlanguage.intentions;

import com.intellij.codeInsight.intention.impl.BaseIntentionAction;
import com.intellij.openapi.editor.Editor;
import com.intellij.openapi.project.Project;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import cool.nofish.mondlanguage.MondCreateModuleQuickFix;
import cool.nofish.mondlanguage.MondModuleIndex;
import cool.nofish.mondlanguage.MondUtil;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

/**
 * Creates an empty module file for an unresolved {@code import} / {@code from} reference.
 */
public final class MondCreateModuleIntention extends BaseIntentionAction {

    private volatile String moduleName = "";

    @Override
    public @NotNull String getText() {
        return moduleName.isEmpty() ? "Create module file" : "Create module '" + moduleName + "'";
    }

    @Override
    public @NotNull String getFamilyName() {
        return "Create Mond module file";
    }

    @Override
    public boolean isAvailable(@NotNull Project project, @Nullable Editor editor, @Nullable PsiFile file) {
        if (editor == null || file == null) {
            return false;
        }
        PsiElement reference = moduleReferenceAt(file, editor.getCaretModel().getOffset());
        if (reference == null) {
            return false;
        }
        String name = MondUtil.moduleFileName(MondModuleIndex.moduleName(reference));
        if (!MondModuleIndex.resolveModule(reference, name).isEmpty()) {
            return false;
        }
        moduleName = name;
        return true;
    }

    @Override
    public void invoke(@NotNull Project project, @Nullable Editor editor, @NotNull PsiFile file) {
        if (editor == null) {
            return;
        }
        PsiElement reference = moduleReferenceAt(file, editor.getCaretModel().getOffset());
        if (reference == null) {
            return;
        }
        new MondCreateModuleQuickFix(reference, MondModuleIndex.moduleName(reference))
                .invoke(project, editor, file);
    }

    private static @Nullable PsiElement moduleReferenceAt(@NotNull PsiFile file, int offset) {
        PsiElement element = file.findElementAt(offset);
        if (element == null && offset > 0) {
            element = file.findElementAt(offset - 1);
        }
        while (element != null && !(element instanceof PsiFile)) {
            if (element.getNode() != null && element.getNode().getElementType() == MondTypes.MODULE_REFERENCE
                    && MondModuleIndex.moduleName(element).length() > 0) {
                return element;
            }
            element = element.getParent();
        }
        return null;
    }
}
