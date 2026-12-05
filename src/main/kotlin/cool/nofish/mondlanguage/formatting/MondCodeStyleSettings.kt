package cool.nofish.mondlanguage.formatting

import com.intellij.psi.codeStyle.CodeStyleSettings
import com.intellij.psi.codeStyle.CustomCodeStyleSettings

/**
 * Mond specific settings stored inside a code style scheme.
 */
class MondCodeStyleSettings(container: CodeStyleSettings) : CustomCodeStyleSettings("Mond", container) {
    /** Put a space inside single line object literals: `{ a: 1 }`. */
    @JvmField
    var SPACE_INSIDE_OBJECT_BRACES: Boolean = true

    /** Number of blank lines kept between two top level declarations. */
    @JvmField
    var BLANK_LINES_BETWEEN_TOP_LEVEL_DECLARATIONS: Int = 1
}
