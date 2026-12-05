package cool.nofish.mondlanguage

import com.intellij.psi.tree.TokenSet
import cool.nofish.mondlanguage.psi.MondTypes

object MondTokenSets {
    @JvmField
    val IDENTIFIERS: TokenSet = TokenSet.create(MondTypes.IDENTIFIER, MondTypes.BACKTICK_IDENTIFIER)

    @JvmField
    val COMMENTS: TokenSet = TokenSet.create(MondTypes.LINE_COMMENT, MondTypes.BLOCK_COMMENT)

    @JvmField
    val STRINGS: TokenSet = TokenSet.create(MondTypes.STRING)
}
