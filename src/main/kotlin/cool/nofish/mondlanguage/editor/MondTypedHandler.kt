package cool.nofish.mondlanguage.editor

import com.intellij.codeInsight.editorActions.TypedHandlerDelegate
import com.intellij.codeInsight.editorActions.TypedHandlerDelegate.Result
import com.intellij.openapi.editor.Document
import com.intellij.openapi.editor.Editor
import com.intellij.openapi.project.Project
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.tree.IElementType
import cool.nofish.mondlanguage.MondLanguage
import cool.nofish.mondlanguage.psi.MondTypes

/**
 * Skips a closing bracket that is already in front of the caret and inserts the closing quote for
 * Mond string literals (the lexer cannot provide a quote token for a half typed literal).
 */
class MondTypedHandler : TypedHandlerDelegate() {
    companion object {
        private const val CLOSING = ")]}"
    }

    override fun charTyped(c: Char, project: Project, editor: Editor, file: PsiFile): Result {
        if (!file.getLanguage().`is`(MondLanguage.INSTANCE)) {
            return Result.CONTINUE
        }
        if (CLOSING.indexOf(c) >= 0) {
            return skipClosingBracket(c, editor, file)
        }
        if (MondQuoteHandler.isQuote(c)) {
            return closeQuote(c, editor, file)
        }
        return Result.CONTINUE
    }

    private fun skipClosingBracket(c: Char, editor: Editor, file: PsiFile): Result {
        val document = editor.getDocument()
        val offset = editor.getCaretModel().getOffset()
        if (offset <= 0 || offset >= document.getTextLength()) {
            return Result.CONTINUE
        }
        if (document.getCharsSequence()[offset] != c) {
            return Result.CONTINUE
        }
        if (isCodeToken(file.findElementAt(offset - 1))) {
            document.deleteString(offset, offset + 1)
            return Result.STOP
        }
        return Result.CONTINUE
    }

    private fun closeQuote(c: Char, editor: Editor, file: PsiFile): Result {
        val document = editor.getDocument()
        val text = document.getCharsSequence()
        val offset = editor.getCaretModel().getOffset()
        if (offset <= 0 || offset > document.getTextLength()) {
            return Result.CONTINUE
        }
        if (offset < document.getTextLength() && text[offset] == c) {
            return Result.CONTINUE
        }
        if (MondQuoteHandler.isEscaped(text, offset - 1)) {
            return Result.CONTINUE
        }
        val previous = file.findElementAt(offset - 2)
        if (previous != null && previous.getNode() != null &&
            previous.getNode().getElementType() == MondTypes.STRING
        ) {
            return Result.CONTINUE
        }
        document.insertString(offset, c.toString())
        return Result.STOP
    }

    private fun isCodeToken(element: PsiElement?): Boolean {
        if (element == null || element.getNode() == null) {
            return false
        }
        val type: IElementType = element.getNode().getElementType()
        return type != MondTypes.STRING && type != MondTypes.LINE_COMMENT && type != MondTypes.BLOCK_COMMENT
    }
}
