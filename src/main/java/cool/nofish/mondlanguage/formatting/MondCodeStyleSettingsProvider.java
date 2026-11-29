package cool.nofish.mondlanguage.formatting;

import com.intellij.lang.Language;
import com.intellij.psi.codeStyle.CodeStyleConfigurable;
import com.intellij.psi.codeStyle.CodeStyleSettings;
import com.intellij.psi.codeStyle.CodeStyleSettingsProvider;
import com.intellij.psi.codeStyle.CustomCodeStyleSettings;
import cool.nofish.mondlanguage.MondLanguage;
import org.jetbrains.annotations.NotNull;

/**
 * Adds the Mond section to {@code Settings | Editor | Code Style}.
 */
public final class MondCodeStyleSettingsProvider extends CodeStyleSettingsProvider {

    @Override
    public @NotNull CustomCodeStyleSettings createCustomSettings(@NotNull CodeStyleSettings settings) {
        return new MondCodeStyleSettings(settings);
    }

    @Override
    public CodeStyleConfigurable createConfigurable(CodeStyleSettings settings,
                                                    CodeStyleSettings originalSettings) {
        return new MondCodeStyleConfigurable(settings);
    }

    @Override
    public @NotNull String getConfigurableDisplayName() {
        return "Mond";
    }

    @Override
    public boolean hasSettingsPage() {
        return true;
    }

    @Override
    public Language getLanguage() {
        return MondLanguage.INSTANCE;
    }
}
