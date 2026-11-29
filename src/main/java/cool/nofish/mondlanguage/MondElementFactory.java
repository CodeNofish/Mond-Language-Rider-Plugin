package cool.nofish.mondlanguage;

import com.intellij.lang.ASTNode;
import com.intellij.openapi.project.Project;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiFileFactory;
import com.intellij.psi.tree.IElementType;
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
        return findNode(createFile(project, "var " + name + " = 0;").getNode(), MondTypes.IDENTIFIER);
    }

    @Nullable
    public static PsiElement createString(@NotNull Project project, @NotNull String value) {
        return findNode(createFile(project, "var s = \"" + value.replace("\"", "\\\"") + "\";").getNode(),
                MondTypes.STRING);
    }

    @Nullable
    private static PsiElement findNode(@NotNull ASTNode node, @NotNull IElementType type) {
        if (node.getElementType() == type) return node.getPsi();
        for (ASTNode child : node.getChildren(null)) {
            PsiElement found = findNode(child, type);
            if (found != null) return found;
        }
        return null;
    }
}
