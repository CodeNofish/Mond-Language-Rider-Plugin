package cool.nofish.mondlanguage.editor

import com.intellij.codeInsight.editorActions.QuoteHandler
import com.intellij.openapi.editor.Editor
import com.intellij.openapi.editor.highlighter.HighlighterIterator
import cool.nofish.mondlanguage.psi.MondTypes

/**
 * Quote handling for Mond string literals.
 *
 * The lexer only produces [MondTypes.STRING] tokens for complete literals, so a freshly
 * typed quote is never part of a literal token. Pair insertion is therefore performed by
 * [MondTypedHandler] and this handler only answers "inside literal" / "skip closing quote"
 * questions, which keeps the two implementations from inserting two closing quotes.
 */
class MondQuoteHandler : QuoteHandler {
    override fun isOpeningQuote(iterator: HighlighterIterator, offset: Int): Boolean = false

    override fun isClosingQuote(iterator: HighlighterIterator, offset: Int): Boolean {
        val text = iterator.getDocument().getCharsSequence()
        if (offset <= 0 || offset > text.length) {
            return false
        }
        val quote = text[offset - 1]
        return isQuote(quote) && !isEscaped(text, offset - 1)
    }

    override fun hasNonClosedLiteral(
        editor: Editor,
        iterator: HighlighterIterator,
        offset: Int
    ): Boolean = false

    override fun isInsideLiteral(iterator: HighlighterIterator): Boolean =
        iterator.getTokenType() == MondTypes.STRING

    companion object {
        @JvmStatic
        fun isQuote(c: Char): Boolean = c == '"' || c == '\''

        @JvmStatic
        fun isEscaped(text: CharSequence, offset: Int): Boolean {
            var backslashes = 0
            var i = offset - 1
            while (i >= 0 && text[i] == '\\') {
                backslashes++
                i--
            }
            return backslashes % 2 == 1
        }
    }
}
