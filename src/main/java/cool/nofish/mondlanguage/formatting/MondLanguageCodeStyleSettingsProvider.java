package cool.nofish.mondlanguage.formatting;

import com.intellij.lang.Language;
import com.intellij.psi.codeStyle.CodeStyleSettingsCustomizable;
import com.intellij.psi.codeStyle.CommonCodeStyleSettings;
import com.intellij.psi.codeStyle.LanguageCodeStyleSettingsProvider;
import cool.nofish.mondlanguage.MondLanguage;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

/**
 * Provides the standard Mond tabs (indent, spaces, blank lines) in the code style dialog.
 */
public final class MondLanguageCodeStyleSettingsProvider extends LanguageCodeStyleSettingsProvider {

    private static final String SAMPLE = """
            // Mond code style sample
            import Math from "Math";

            const PI = 3.14;

            fun add(a, b) -> a + b;

            fun greet(name) {
                var message = "Hello, " + name;
                printLn(message);
                return message;
            }

            seq numbers() {
                yield 1;
                yield 2;
            }

            foreach (var item in [1, 2, 3]) {
                if (item > 1) {
                    printLn(item);
                } else {
                    printLn("small");
                }
            }

            var config = { retries: 3, timeout: 1000 };
            """;

    @Override
    public @NotNull Language getLanguage() {
        return MondLanguage.INSTANCE;
    }

    @Override
    public @Nullable String getCodeSample(@NotNull SettingsType settingsType) {
        return SAMPLE;
    }

    @Override
    public void customizeDefaults(@NotNull CommonCodeStyleSettings settings,
                                  @NotNull CommonCodeStyleSettings.IndentOptions indentOptions) {
        settings.KEEP_LINE_BREAKS = true;
        indentOptions.INDENT_SIZE = 4;
        indentOptions.TAB_SIZE = 4;
        indentOptions.USE_TAB_CHARACTER = false;
        indentOptions.CONTINUATION_INDENT_SIZE = 8;
        indentOptions.SMART_TABS = false;
    }

    @Override
    public void customizeSettings(@NotNull CodeStyleSettingsCustomizable customizable,
                                  @NotNull SettingsType settingsType) {
        if (settingsType == SettingsType.SPACING_SETTINGS) {
            customizable.showAllStandardOptions();
        } else if (settingsType == SettingsType.BLANK_LINES_SETTINGS) {
            customizable.showAllStandardOptions();
        }
    }
}
