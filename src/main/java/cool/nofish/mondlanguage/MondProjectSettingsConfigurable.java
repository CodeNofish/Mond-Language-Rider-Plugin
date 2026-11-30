package cool.nofish.mondlanguage;

import com.intellij.openapi.options.Configurable;
import com.intellij.openapi.options.SearchableConfigurable;
import com.intellij.openapi.project.Project;
import org.jetbrains.annotations.Nls;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import javax.swing.BoxLayout;
import javax.swing.JCheckBox;
import javax.swing.JComponent;
import javax.swing.JLabel;
import javax.swing.JPanel;
import javax.swing.JScrollPane;
import javax.swing.JTextArea;
import java.util.Arrays;
import java.util.List;

public final class MondProjectSettingsConfigurable implements SearchableConfigurable {
    private final MondProjectSettings settings;
    private JPanel panel;
    private JTextArea searchDirectories;
    private JTextArea providedGlobals;
    private JCheckBox searchBesideScript;
    private JCheckBox useImplicitGlobals;
    private JCheckBox makeRootDeclarationsGlobal;
    private JCheckBox autoImportEnabled;

    public MondProjectSettingsConfigurable(@NotNull Project project) {
        settings = MondProjectSettings.getInstance(project);
    }

    @NotNull
    @Override
    public String getId() {
        return "mond.project.settings";
    }

    @Nls
    @Override
    public String getDisplayName() {
        return "Mond";
    }

    @Override
    public @Nullable JComponent createComponent() {
        if (panel != null) return panel;
        panel = new JPanel();
        panel.setLayout(new BoxLayout(panel, BoxLayout.Y_AXIS));

        panel.add(new JLabel("Module search directories (one per line):"));
        searchDirectories = new JTextArea(4, 40);
        panel.add(new JScrollPane(searchDirectories));

        panel.add(new JLabel("Provided globals / builtins (one per line):"));
        providedGlobals = new JTextArea(4, 40);
        panel.add(new JScrollPane(providedGlobals));

        searchBesideScript = new JCheckBox("Search beside the current script");
        useImplicitGlobals = new JCheckBox("Allow implicit globals for undefined identifiers");
        makeRootDeclarationsGlobal = new JCheckBox("Make root declarations global");
        autoImportEnabled = new JCheckBox("Enable automatic import completion");
        panel.add(searchBesideScript);
        panel.add(useImplicitGlobals);
        panel.add(makeRootDeclarationsGlobal);
        panel.add(autoImportEnabled);

        reset();
        return panel;
    }

    @Override
    public boolean isModified() {
        return searchDirectories != null && (!sameLines(searchDirectories.getText(), settings.getSearchDirectories())
                || !sameLines(providedGlobals.getText(), settings.getProvidedGlobals())
                || searchBesideScript.isSelected() != settings.isSearchBesideScript()
                || useImplicitGlobals.isSelected() != settings.isUseImplicitGlobals()
                || makeRootDeclarationsGlobal.isSelected() != settings.isMakeRootDeclarationsGlobal()
                || autoImportEnabled.isSelected() != settings.isAutoImportEnabled());
    }

    @Override
    public void apply() {
        if (searchDirectories == null) return;
        settings.setSearchDirectories(lines(searchDirectories.getText()));
        settings.setProvidedGlobals(lines(providedGlobals.getText()));
        settings.setSearchBesideScript(searchBesideScript.isSelected());
        settings.setUseImplicitGlobals(useImplicitGlobals.isSelected());
        settings.setMakeRootDeclarationsGlobal(makeRootDeclarationsGlobal.isSelected());
        settings.setAutoImportEnabled(autoImportEnabled.isSelected());
    }

    @Override
    public void reset() {
        if (searchDirectories == null) return;
        searchDirectories.setText(join(settings.getSearchDirectories()));
        providedGlobals.setText(join(settings.getProvidedGlobals()));
        searchBesideScript.setSelected(settings.isSearchBesideScript());
        useImplicitGlobals.setSelected(settings.isUseImplicitGlobals());
        makeRootDeclarationsGlobal.setSelected(settings.isMakeRootDeclarationsGlobal());
        autoImportEnabled.setSelected(settings.isAutoImportEnabled());
    }

    public void disposeUIComponent() {
        panel = null;
        searchDirectories = null;
        providedGlobals = null;
        searchBesideScript = null;
        useImplicitGlobals = null;
        makeRootDeclarationsGlobal = null;
        autoImportEnabled = null;
    }

    private static List<String> lines(String text) {
        return Arrays.stream(text.split("\\R"))
                .map(String::trim)
                .filter(line -> !line.isEmpty())
                .toList();
    }

    private static String join(List<String> lines) {
        return String.join("\n", lines);
    }

    private static boolean sameLines(String text, List<String> expected) {
        return lines(text).equals(expected);
    }
}
