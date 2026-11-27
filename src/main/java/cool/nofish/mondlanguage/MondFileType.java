package cool.nofish.mondlanguage;

import com.intellij.openapi.fileTypes.LanguageFileType;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import javax.swing.Icon;

public final class MondFileType extends LanguageFileType {
    public static final MondFileType INSTANCE = new MondFileType();

    private MondFileType() {
        super(MondLanguage.INSTANCE);
    }

    @NotNull
    @Override
    public String getName() {
        return "Mond file";
    }

    @NotNull
    @Override
    public String getDescription() {
        return "Mond script";
    }

    @NotNull
    @Override
    public String getDefaultExtension() {
        return "mnd";
    }

    @Nullable
    @Override
    public Icon getIcon() {
        return MondIcons.FILE;
    }
}
