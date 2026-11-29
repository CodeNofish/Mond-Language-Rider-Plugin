package cool.nofish.mondlanguage.editor;

import com.intellij.codeInsight.editorActions.TypedHandlerDelegate;
import com.intellij.openapi.editor.Document;
import com.intellij.openapi.editor.Editor;
import com.intellij.openapi.project.Project;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.tree.IElementType;
import cool.nofish.mondlanguage.MondLanguage;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

/**
 * Skips a closing bracket that is already in front of the caret and inserts the closing quote for
 * Mond string literals (the lexer cannot provide a quote token for a half typed literal).
 */
public final class MondTypedHandler extends TypedHandlerDelegate {

    private static final String CLOSING = ")]}";

    @Override
    public @NotNull Result charTyped(char c, @NotNull Project project, @NotNull Editor editor,
                                     @NotNull PsiFile file) {
        if (!file.getLanguage().is(MondLanguage.INSTANCE)) {
            return Result.CONTINUE;
        }
        if (CLOSING.indexOf(c) >= 0) {
            return skipClosingBracket(c, editor, file);
        }
        if (MondQuoteHandler.isQuote(c)) {
            return closeQuote(c, editor, file);
        }
        return Result.CONTINUE;
    }

    private static @NotNull Result skipClosingBracket(char c, @NotNull Editor editor, @NotNull PsiFile file) {
        Document document = editor.getDocument();
        int offset = editor.getCaretModel().getOffset();
        if (offset <= 0 || offset >= document.getTextLength()) {
            return Result.CONTINUE;
        }
        if (document.getCharsSequence().charAt(offset) != c) {
            return Result.CONTINUE;
        }
        if (isCodeToken(file.findElementAt(offset - 1))) {
            document.deleteString(offset, offset + 1);
            return Result.STOP;
        }
        return Result.CONTINUE;
    }

    private static @NotNull Result closeQuote(char c, @NotNull Editor editor, @NotNull PsiFile file) {
        Document document = editor.getDocument();
        CharSequence text = document.getCharsSequence();
        int offset = editor.getCaretModel().getOffset();
        if (offset <= 0 || offset > document.getTextLength()) {
            return Result.CONTINUE;
        }
        if (offset < document.getTextLength() && text.charAt(offset) == c) {
            return Result.CONTINUE;
        }
        if (MondQuoteHandler.isEscaped(text, offset - 1)) {
            return Result.CONTINUE;
        }
        PsiElement previous = file.findElementAt(offset - 2);
        if (previous != null && previous.getNode() != null
                && previous.getNode().getElementType() == MondTypes.STRING) {
            return Result.CONTINUE;
        }
        document.insertString(offset, String.valueOf(c));
        return Result.STOP;
    }

    private static boolean isCodeToken(PsiElement element) {
        if (element == null || element.getNode() == null) {
            return false;
        }
        IElementType type = element.getNode().getElementType();
        return type != MondTypes.STRING && type != MondTypes.LINE_COMMENT && type != MondTypes.BLOCK_COMMENT;
    }
}
