package cool.nofish.mondlanguage.formatting;

import com.intellij.psi.codeStyle.CodeStyleConfigurable;
import com.intellij.psi.codeStyle.CodeStyleSettings;
import com.intellij.ui.JBIntSpinner;
import com.intellij.util.ui.FormBuilder;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import javax.swing.JCheckBox;
import javax.swing.JComponent;
import javax.swing.JPanel;

/**
 * Small panel with Mond specific formatting options. Standard indentation, spacing and wrapping
 * options are provided by {@link MondLanguageCodeStyleSettingsProvider}.
 */
public final class MondCodeStyleConfigurable implements CodeStyleConfigurable {

    private CodeStyleSettings mySettings;
    private JCheckBox mySpaceInsideObjectBraces;
    private JBIntSpinner myBlankLines;
    private JPanel myPanel;

    public MondCodeStyleConfigurable(@NotNull CodeStyleSettings settings) {
        mySettings = settings;
    }

    @Override
    public String getDisplayName() {
        return "Mond";
    }

    @Override
    public @Nullable String getHelpTopic() {
        return null;
    }

    @Override
    public @NotNull JComponent createComponent() {
        if (myPanel == null) {
            mySpaceInsideObjectBraces = new JCheckBox("Space inside object braces: { a: 1 }");
            myBlankLines = new JBIntSpinner(1, 0, 5);
            myBlankLines.setToolTipText("Blank lines between top level declarations");
            myPanel = FormBuilder.createFormBuilder()
                    .addComponent(mySpaceInsideObjectBraces)
                    .addLabeledComponent("Blank lines between top level declarations:", myBlankLines)
                    .addComponentFillVertically(new JPanel(), 0)
                    .getPanel();
        }
        return myPanel;
    }

    private MondCodeStyleSettings mond() {
        return mySettings.getCustomSettings(MondCodeStyleSettings.class);
    }

    @Override
    public boolean isModified() {
        if (myPanel == null) {
            return false;
        }
        MondCodeStyleSettings settings = mond();
        return mySpaceInsideObjectBraces.isSelected() != settings.SPACE_INSIDE_OBJECT_BRACES
                || ((Number) myBlankLines.getValue()).intValue()
                != settings.BLANK_LINES_BETWEEN_TOP_LEVEL_DECLARATIONS;
    }

    @Override
    public void apply(CodeStyleSettings settings) {
        mySettings = settings;
        apply();
    }

    @Override
    public void reset(CodeStyleSettings settings) {
        mySettings = settings;
        reset();
    }

    @Override
    public void apply() {
        if (myPanel == null) {
            return;
        }
        MondCodeStyleSettings settings = mond();
        settings.SPACE_INSIDE_OBJECT_BRACES = mySpaceInsideObjectBraces.isSelected();
        settings.BLANK_LINES_BETWEEN_TOP_LEVEL_DECLARATIONS =
                ((Number) myBlankLines.getValue()).intValue();
    }

    @Override
    public void reset() {
        if (myPanel == null) {
            return;
        }
        MondCodeStyleSettings settings = mond();
        mySpaceInsideObjectBraces.setSelected(settings.SPACE_INSIDE_OBJECT_BRACES);
        myBlankLines.setValue(settings.BLANK_LINES_BETWEEN_TOP_LEVEL_DECLARATIONS);
    }

    @Override
    public void disposeUIResources() {
        myPanel = null;
        mySpaceInsideObjectBraces = null;
        myBlankLines = null;
    }
}
