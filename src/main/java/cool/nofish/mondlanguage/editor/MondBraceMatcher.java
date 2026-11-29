package cool.nofish.mondlanguage.editor;

import com.intellij.lang.BracePair;
import com.intellij.lang.PairedBraceMatcher;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.psi.MondBlock;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

/**
 * Pairs parentheses, brackets and braces for navigation, auto insertion and rainbow highlighting.
 */
public final class MondBraceMatcher implements PairedBraceMatcher {

    private static final BracePair[] PAIRS = {
            new BracePair(MondTypes.LPAREN, MondTypes.RPAREN, false),
            new BracePair(MondTypes.LBRACKET, MondTypes.RBRACKET, false),
            new BracePair(MondTypes.LBRACE, MondTypes.RBRACE, true)
    };

    @Override
    public BracePair @NotNull [] getPairs() {
        return PAIRS;
    }

    @Override
    public boolean isPairedBracesAllowedBeforeType(@NotNull IElementType lbraceType,
                                                   @Nullable IElementType contextType) {
        if (contextType == null) {
            return true;
        }
        return contextType != MondTypes.IDENTIFIER && contextType != MondTypes.BACKTICK_IDENTIFIER
                && contextType != MondTypes.NUMBER && contextType != MondTypes.STRING;
    }

    @Override
    public int getCodeConstructStart(@NotNull PsiFile file, int openingBraceOffset) {
        PsiElement element = file.findElementAt(openingBraceOffset);
        MondBlock block = PsiTreeUtil.getParentOfType(element, MondBlock.class, false);
        if (block != null && block.getTextRange() != null) {
            return block.getTextRange().getStartOffset();
        }
        return openingBraceOffset;
    }
}
