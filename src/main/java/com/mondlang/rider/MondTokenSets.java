package com.mondlang.rider;

import com.intellij.psi.tree.TokenSet;
import com.mondlang.rider.psi.MondTypes;

public final class MondTokenSets {
    public static final TokenSet IDENTIFIERS = TokenSet.create(MondTypes.IDENTIFIER);
    public static final TokenSet COMMENTS = TokenSet.create(MondTypes.LINE_COMMENT, MondTypes.BLOCK_COMMENT);
    public static final TokenSet STRINGS = TokenSet.create(MondTypes.STRING);

    private MondTokenSets() {
    }
}
