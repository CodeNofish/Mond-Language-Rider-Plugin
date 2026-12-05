package cool.nofish.mondlanguage.editor

import com.intellij.lang.BracePair
import com.intellij.lang.PairedBraceMatcher
import com.intellij.psi.PsiFile
import com.intellij.psi.tree.IElementType
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.psi.MondBlock as PsiMondBlock
import cool.nofish.mondlanguage.psi.MondTypes

/**
 * Pairs parentheses, brackets and braces for navigation, auto insertion and rainbow highlighting.
 */
class MondBraceMatcher : PairedBraceMatcher {
    companion object {
        private val PAIRS = arrayOf(
            BracePair(MondTypes.LPAREN, MondTypes.RPAREN, false),
            BracePair(MondTypes.LBRACKET, MondTypes.RBRACKET, false),
            BracePair(MondTypes.LBRACE, MondTypes.RBRACE, true)
        )
    }

    override fun getPairs(): Array<BracePair> = PAIRS

    override fun isPairedBracesAllowedBeforeType(
        lbraceType: IElementType,
        contextType: IElementType?
    ): Boolean {
        if (contextType == null) {
            return true
        }
        return contextType != MondTypes.IDENTIFIER && contextType != MondTypes.BACKTICK_IDENTIFIER &&
            contextType != MondTypes.NUMBER && contextType != MondTypes.STRING
    }

    override fun getCodeConstructStart(file: PsiFile, openingBraceOffset: Int): Int {
        val element = file.findElementAt(openingBraceOffset)
        val block = PsiTreeUtil.getParentOfType(element, PsiMondBlock::class.java, false)
        return block?.getTextRange()?.getStartOffset() ?: openingBraceOffset
    }
}
