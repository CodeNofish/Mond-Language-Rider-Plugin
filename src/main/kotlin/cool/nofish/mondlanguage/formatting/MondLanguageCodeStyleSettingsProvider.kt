package cool.nofish.mondlanguage.formatting

import com.intellij.lang.Language
import com.intellij.psi.codeStyle.CodeStyleSettingsCustomizable
import com.intellij.psi.codeStyle.CommonCodeStyleSettings
import com.intellij.psi.codeStyle.LanguageCodeStyleSettingsProvider
import com.intellij.psi.codeStyle.LanguageCodeStyleSettingsProvider.SettingsType
import cool.nofish.mondlanguage.MondLanguage

class MondLanguageCodeStyleSettingsProvider : LanguageCodeStyleSettingsProvider() {
    companion object {
        private val SAMPLE = """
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
            """.trimIndent() + "\n"
    }

    override fun getLanguage(): Language = MondLanguage.INSTANCE

    override fun getCodeSample(settingsType: SettingsType): String? = SAMPLE

    override fun customizeDefaults(
        settings: CommonCodeStyleSettings,
        indentOptions: CommonCodeStyleSettings.IndentOptions
    ) {
        settings.KEEP_LINE_BREAKS = true
        indentOptions.INDENT_SIZE = 4
        indentOptions.TAB_SIZE = 4
        indentOptions.USE_TAB_CHARACTER = false
        indentOptions.CONTINUATION_INDENT_SIZE = 8
        indentOptions.SMART_TABS = false
    }

    override fun customizeSettings(
        customizable: CodeStyleSettingsCustomizable,
        settingsType: SettingsType
    ) {
        if (settingsType == SettingsType.SPACING_SETTINGS) {
            customizable.showAllStandardOptions()
        } else if (settingsType == SettingsType.BLANK_LINES_SETTINGS) {
            customizable.showAllStandardOptions()
        }
    }
}
