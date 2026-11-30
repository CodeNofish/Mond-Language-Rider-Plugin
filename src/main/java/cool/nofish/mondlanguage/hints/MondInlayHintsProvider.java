package cool.nofish.mondlanguage.hints;

import com.intellij.codeInsight.hints.ChangeListener;
import com.intellij.codeInsight.hints.FactoryInlayHintsCollector;
import com.intellij.codeInsight.hints.ImmediateConfigurable;
import com.intellij.codeInsight.hints.InlayGroup;
import com.intellij.codeInsight.hints.InlayHintsCollector;
import com.intellij.codeInsight.hints.InlayHintsProvider;
import com.intellij.codeInsight.hints.InlayHintsSink;
import com.intellij.codeInsight.hints.SettingsKey;
import com.intellij.openapi.editor.Editor;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import javax.swing.JCheckBox;
import javax.swing.JComponent;
import javax.swing.JPanel;
import java.awt.BorderLayout;
import java.util.List;

/**
 * Inlay hints for literal value kinds on `var`/`const` initializers.
 * Parameter names are provided separately by {@link MondParameterHintsProvider}.
 */
public final class MondInlayHintsProvider implements InlayHintsProvider<MondInlayHintsProvider.Settings> {

    /** Persisted settings; plain bean so that platform serialization can restore it. */
    public static final class Settings {
        public boolean literalKindHints = true;
    }

    private static final SettingsKey<Settings> KEY = new SettingsKey<>("Mond.inlayHints");

    @Override
    public @NotNull Settings createSettings() {
        return new Settings();
    }

    @Override
    public @NotNull String getName() {
        return "Literal value kinds";
    }

    @Override
    public @NotNull SettingsKey<Settings> getKey() {
        return KEY;
    }

    @Override
    public @NotNull String getPreviewText() {
        return "var retries = 3;\nvar label = \"mond\";\nvar flags = [true];\n";
    }

    @Override
    public @NotNull InlayGroup getGroup() {
        return InlayGroup.VALUES_GROUP;
    }

    @Override
    public @Nullable InlayHintsCollector getCollectorFor(@NotNull PsiFile file, @NotNull Editor editor,
                                                         @NotNull Settings settings, @NotNull InlayHintsSink sink) {
        if (!settings.literalKindHints) {
            return null;
        }
        List<MondInlayHintComputer.HintData> hints = MondInlayHintComputer.literalKindHints(file);
        return new FactoryInlayHintsCollector(editor) {
            @Override
            public boolean collect(@NotNull PsiElement element, @NotNull Editor currentEditor,
                                   @NotNull InlayHintsSink currentSink) {
                if (!(element instanceof PsiFile)) {
                    return true;
                }
                for (MondInlayHintComputer.HintData hint : hints) {
                    // 四参重载：三参 addInlineElement 在 2026.3 已废弃
                    currentSink.addInlineElement(hint.offset(), false, getFactory().smallText(hint.text()), false);
                }
                return true;
            }
        };
    }

    @Override
    public @NotNull ImmediateConfigurable createConfigurable(@NotNull Settings settings) {
        return new ImmediateConfigurable() {
            @Override
            public @NotNull JComponent createComponent(@NotNull ChangeListener listener) {
                JCheckBox checkbox = new JCheckBox("Show literal value kind hints", settings.literalKindHints);
                checkbox.addActionListener(event -> {
                    settings.literalKindHints = checkbox.isSelected();
                    listener.settingsChanged();
                });
                JPanel panel = new JPanel(new BorderLayout());
                panel.add(checkbox, BorderLayout.NORTH);
                return panel;
            }

            @Override
            public @NotNull String getMainCheckboxText() {
                return "Show literal value kind hints";
            }
        };
    }
}
