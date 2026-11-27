package cool.nofish.mondlanguage;

import com.intellij.openapi.project.Project;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiFileFactory;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

public final class MondElementFactory {
    private MondElementFactory() {
    }

    @NotNull
    public static PsiFile createFile(@NotNull Project project, @NotNull String text) {
        return PsiFileFactory.getInstance(project).createFileFromText("dummy.mnd", MondFileType.INSTANCE, text);
    }

    @Nullable
    public static PsiElement createIdentifier(@NotNull Project project, @NotNull String name) {
        return findIdentifier(createFile(project, "var " + name + " = 0;"));
    }

    @Nullable
    private static PsiElement findIdentifier(@NotNull PsiElement element) {
        if (element.getNode().getElementType() == MondTypes.IDENTIFIER) {
            return element;
        }
        for (PsiElement child : element.getChildren()) {
            PsiElement found = findIdentifier(child);
            if (found != null) return found;
        }
        return null;
    }
}
