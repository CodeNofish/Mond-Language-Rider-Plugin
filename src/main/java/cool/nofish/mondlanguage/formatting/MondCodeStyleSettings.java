package cool.nofish.mondlanguage.formatting;

import com.intellij.psi.codeStyle.CodeStyleSettings;
import com.intellij.psi.codeStyle.CustomCodeStyleSettings;

/**
 * Mond specific settings stored inside a code style scheme.
 */
public final class MondCodeStyleSettings extends CustomCodeStyleSettings {

    /** Put a space inside single line object literals: {@code { a: 1 }}. */
    public boolean SPACE_INSIDE_OBJECT_BRACES = true;

    /** Number of blank lines kept between two top level declarations. */
    public int BLANK_LINES_BETWEEN_TOP_LEVEL_DECLARATIONS = 1;

    public MondCodeStyleSettings(CodeStyleSettings container) {
        super("Mond", container);
    }
}
