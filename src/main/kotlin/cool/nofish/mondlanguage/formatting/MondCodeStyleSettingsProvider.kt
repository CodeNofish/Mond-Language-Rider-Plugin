package cool.nofish.mondlanguage.formatting

import com.intellij.lang.Language
import com.intellij.psi.codeStyle.CodeStyleConfigurable
import com.intellij.psi.codeStyle.CodeStyleSettings
import com.intellij.psi.codeStyle.CodeStyleSettingsProvider
import com.intellij.psi.codeStyle.CustomCodeStyleSettings
import cool.nofish.mondlanguage.MondLanguage

class MondCodeStyleSettingsProvider : CodeStyleSettingsProvider() {
    override fun createCustomSettings(settings: CodeStyleSettings): CustomCodeStyleSettings =
        MondCodeStyleSettings(settings)

    override fun createConfigurable(
        settings: CodeStyleSettings,
        originalSettings: CodeStyleSettings
    ): CodeStyleConfigurable = MondCodeStyleConfigurable(settings)

    override fun getConfigurableDisplayName(): String = "Mond"

    override fun hasSettingsPage(): Boolean = true

    override fun getLanguage(): Language = MondLanguage.INSTANCE
}
