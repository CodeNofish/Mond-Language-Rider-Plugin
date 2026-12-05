package cool.nofish.mondlanguage.spellcheck

import com.intellij.psi.PsiElement
import com.intellij.psi.tree.IElementType
import com.intellij.spellchecker.tokenizer.SpellcheckingStrategy
import com.intellij.spellchecker.tokenizer.Tokenizer
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull

/**
 * Spell checks comments and string literals only. Identifiers, keywords and module paths are code,
 * not prose, so they are skipped.
 */
class MondSpellcheckingStrategy : SpellcheckingStrategy() {

    @NotNull
    override fun getTokenizer(@NotNull element: PsiElement): Tokenizer<PsiElement> {
        val type: IElementType? = if (element.getNode() == null) null else element.getNode().getElementType()
        return when {
            type === MondTypes.LINE_COMMENT || type === MondTypes.BLOCK_COMMENT || type === MondTypes.STRING ->
                SpellcheckingStrategy.TEXT_TOKENIZER
            else -> SpellcheckingStrategy.EMPTY_TOKENIZER
        }
    }
}
