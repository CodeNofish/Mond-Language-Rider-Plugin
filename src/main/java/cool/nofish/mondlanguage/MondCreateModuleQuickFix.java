package cool.nofish.mondlanguage;

import com.intellij.codeInsight.intention.impl.BaseIntentionAction;
import com.intellij.openapi.application.WriteAction;
import com.intellij.openapi.editor.Editor;
import com.intellij.openapi.project.Project;
import com.intellij.psi.PsiDirectory;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiFileFactory;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

public class MondCreateModuleQuickFix extends BaseIntentionAction {
    private final PsiElement context;
    private final String moduleName;

    public MondCreateModuleQuickFix(@NotNull PsiElement context, @NotNull String moduleName) {
        this.context = context;
        this.moduleName = moduleName;
        setText("Create module '" + moduleName + ".mnd'");
    }

    @NotNull
    @Override
    public String getFamilyName() {
        return "Create Mond module";
    }

    @Override
    public boolean isAvailable(@NotNull Project project, @Nullable Editor editor, @Nullable PsiFile file) {
        return context.isValid() && context.getContainingFile() != null;
    }

    @Override
    public void invoke(@NotNull Project project, @Nullable Editor editor, @NotNull PsiFile file) {
        PsiFile containingFile = context.getContainingFile();
        if (containingFile == null) return;
        PsiDirectory directory = containingFile.getContainingDirectory();
        if (directory == null) return;
        String fileName = moduleName.endsWith(".mnd") ? moduleName : moduleName + ".mnd";
        WriteAction.run(() -> {
            if (directory.findFile(fileName) == null) {
                PsiFile created = PsiFileFactory.getInstance(project)
                        .createFileFromText(fileName, MondFileType.INSTANCE, "");
                directory.add(created);
            }
        });
    }
}
