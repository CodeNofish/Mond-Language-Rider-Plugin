package cool.nofish.mondlanguage.spellcheck;

import com.intellij.psi.PsiElement;
import com.intellij.psi.tree.IElementType;
import com.intellij.spellchecker.tokenizer.SpellcheckingStrategy;
import com.intellij.spellchecker.tokenizer.Tokenizer;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

/**
 * Spell checks comments and string literals only. Identifiers, keywords and module paths are code,
 * not prose, so they are skipped.
 */
public final class MondSpellcheckingStrategy extends SpellcheckingStrategy {

    @Override
    public @NotNull Tokenizer getTokenizer(@NotNull PsiElement element) {
        IElementType type = element.getNode() == null ? null : element.getNode().getElementType();
        if (type == MondTypes.LINE_COMMENT || type == MondTypes.BLOCK_COMMENT || type == MondTypes.STRING) {
            return TEXT_TOKENIZER;
        }
        return EMPTY_TOKENIZER;
    }
}
