package cool.nofish.mondlanguage;

import com.intellij.psi.tree.TokenSet;
import cool.nofish.mondlanguage.psi.MondTypes;

public final class MondTokenSets {
    public static final TokenSet IDENTIFIERS = TokenSet.create(MondTypes.IDENTIFIER, MondTypes.BACKTICK_IDENTIFIER);
    public static final TokenSet COMMENTS = TokenSet.create(MondTypes.LINE_COMMENT, MondTypes.BLOCK_COMMENT);
    public static final TokenSet STRINGS = TokenSet.create(MondTypes.STRING);

    private MondTokenSets() {
    }
}
