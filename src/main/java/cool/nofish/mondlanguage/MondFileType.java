package cool.nofish.mondlanguage;

import com.intellij.openapi.fileTypes.LanguageFileType;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import javax.swing.Icon;
import java.util.List;

public final class MondFileType extends LanguageFileType {
    public static final MondFileType INSTANCE = new MondFileType();
    public static final String DEFAULT_EXTENSION = "mnd";
    public static final List<String> EXTENSIONS = List.of(DEFAULT_EXTENSION, "mond");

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
        return DEFAULT_EXTENSION;
    }

    @Nullable
    @Override
    public Icon getIcon() {
        return MondIcons.FILE;
    }
}
