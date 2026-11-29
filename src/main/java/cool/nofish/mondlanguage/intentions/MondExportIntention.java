package cool.nofish.mondlanguage.intentions;

import com.intellij.codeInsight.intention.impl.BaseIntentionAction;
import com.intellij.openapi.command.WriteCommandAction;
import com.intellij.openapi.editor.Document;
import com.intellij.openapi.editor.Editor;
import com.intellij.openapi.project.Project;
import com.intellij.psi.PsiDocumentManager;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.tree.IElementType;
import cool.nofish.mondlanguage.MondModuleIndex;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.Set;

/**
 * Adds the {@code export} modifier to a top level declaration that supports it.
 */
public final class MondExportIntention extends BaseIntentionAction {

    private static final Set<IElementType> EXPORTABLE = Set.of(
            MondTypes.FUNCTION_DECLARATION,
            MondTypes.SEQ_DECLARATION,
            MondTypes.UDO_DECLARATION,
            MondTypes.CONST_DECLARATION
    );

    @Override
    public @NotNull String getText() {
        return "Add 'export' modifier";
    }

    @Override
    public @NotNull String getFamilyName() {
        return "Add Mond export modifier";
    }

    @Override
    public boolean isAvailable(@NotNull Project project, @Nullable Editor editor, @Nullable PsiFile file) {
        if (editor == null || file == null) {
            return false;
        }
        PsiElement declaration = exportableAt(file, editor.getCaretModel().getOffset());
        return declaration != null;
    }

    @Override
    public void invoke(@NotNull Project project, @Nullable Editor editor, @NotNull PsiFile file) {
        if (editor == null) {
            return;
        }
        PsiElement declaration = exportableAt(file, editor.getCaretModel().getOffset());
        if (declaration == null) {
            return;
        }
        Document document = editor.getDocument();
        int offset = declaration.getTextRange().getStartOffset();
        WriteCommandAction.runWriteCommandAction(project, getText(), null, () -> {
            document.insertString(offset, "export ");
            PsiDocumentManager.getInstance(project).commitDocument(document);
        }, file);
    }

    private static @Nullable PsiElement exportableAt(@NotNull PsiFile file, int offset) {
        PsiElement element = file.findElementAt(offset);
        if (element == null && offset > 0) {
            element = file.findElementAt(offset - 1);
        }
        while (element != null && !(element instanceof PsiFile)) {
            if (element.getNode() != null && EXPORTABLE.contains(element.getNode().getElementType())) {
                // Only the innermost declaration matters; a nested declaration is not exportable.
                return isTopLevel(element) && !MondModuleIndex.isExportedDeclaration(element) ? element : null;
            }
            element = element.getParent();
        }
        return null;
    }

    private static boolean isTopLevel(@NotNull PsiElement declaration) {
        PsiElement current = declaration.getParent();
        while (current != null && current.getNode() != null) {
            if (current instanceof PsiFile) {
                return true;
            }
            IElementType type = current.getNode().getElementType();
            if (type != MondTypes.STATEMENT && type != MondTypes.DECORATOR_STATEMENT
                    && type != MondTypes.EXPORT_STATEMENT) {
                return false;
            }
            current = current.getParent();
        }
        return false;
    }
}
