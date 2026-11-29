package cool.nofish.mondlanguage.editor;

import com.intellij.codeInsight.editorActions.QuoteHandler;
import com.intellij.openapi.editor.Editor;
import com.intellij.openapi.editor.highlighter.HighlighterIterator;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

/**
 * Quote handling for Mond string literals.
 *
 * <p>The lexer only produces {@link MondTypes#STRING} tokens for complete literals, so a freshly
 * typed quote is never part of a literal token. Pair insertion is therefore performed by
 * {@link MondTypedHandler} and this handler only answers "inside literal" / "skip closing quote"
 * questions, which keeps the two implementations from inserting two closing quotes.</p>
 */
public final class MondQuoteHandler implements QuoteHandler {

    @Override
    public boolean isOpeningQuote(@NotNull HighlighterIterator iterator, int offset) {
        return false;
    }

    @Override
    public boolean isClosingQuote(@NotNull HighlighterIterator iterator, int offset) {
        CharSequence text = iterator.getDocument().getCharsSequence();
        if (offset <= 0 || offset > text.length()) {
            return false;
        }
        char quote = text.charAt(offset - 1);
        return isQuote(quote) && !isEscaped(text, offset - 1);
    }

    @Override
    public boolean hasNonClosedLiteral(@NotNull Editor editor, @NotNull HighlighterIterator iterator, int offset) {
        return false;
    }

    @Override
    public boolean isInsideLiteral(@NotNull HighlighterIterator iterator) {
        return iterator.getTokenType() == MondTypes.STRING;
    }

    static boolean isQuote(char c) {
        return c == '"' || c == '\'';
    }

    static boolean isEscaped(@NotNull CharSequence text, int offset) {
        int backslashes = 0;
        for (int i = offset - 1; i >= 0 && text.charAt(i) == '\\'; i--) {
            backslashes++;
        }
        return backslashes % 2 == 1;
    }
}
