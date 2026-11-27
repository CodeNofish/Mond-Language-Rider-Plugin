package cool.nofish.mondlanguage;

import com.intellij.lang.Language;
import org.jetbrains.annotations.NotNull;

public final class MondLanguage extends Language {
    public static final MondLanguage INSTANCE = new MondLanguage();

    private MondLanguage() {
        super("Mond");
    }

    @NotNull
    @Override
    public String getDisplayName() {
        return "Mond";
    }
}
