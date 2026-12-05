package cool.nofish.mondlanguage.hints

import com.intellij.codeInsight.hints.ChangeListener
import com.intellij.codeInsight.hints.FactoryInlayHintsCollector
import com.intellij.codeInsight.hints.ImmediateConfigurable
import com.intellij.codeInsight.hints.InlayGroup
import com.intellij.codeInsight.hints.InlayHintsCollector
import com.intellij.codeInsight.hints.InlayHintsProvider
import com.intellij.codeInsight.hints.InlayHintsSink
import com.intellij.codeInsight.hints.SettingsKey
import com.intellij.openapi.editor.Editor
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import cool.nofish.mondlanguage.MondI18n
import org.jetbrains.annotations.NotNull
import org.jetbrains.annotations.Nullable
import java.awt.BorderLayout
import javax.swing.JCheckBox
import javax.swing.JComponent
import javax.swing.JPanel

/**
 * Inlay hints for literal value kinds on `var`/`const` initializers.
 * Parameter names are provided separately by [MondParameterHintsProvider].
 */
class MondInlayHintsProvider : InlayHintsProvider<MondInlayHintsProvider.Settings> {

    /** Persisted settings; plain bean so that platform serialization can restore it. */
    class Settings {
        @JvmField
        var literalKindHints: Boolean = true
    }

    companion object {
        private val KEY = SettingsKey<Settings>("Mond.inlayHints")
    }

    @NotNull
    override fun createSettings(): Settings = Settings()

    override val name: String
        get() = MondI18n.message("hints.literal.name")

    override val key: SettingsKey<Settings>
        get() = KEY

    override val previewText: String
        get() = MondI18n.message("hints.literal.preview")

    override val group: InlayGroup
        get() = InlayGroup.VALUES_GROUP

    @Nullable
    override fun getCollectorFor(
        @NotNull file: PsiFile,
        @NotNull editor: Editor,
        @NotNull settings: Settings,
        @NotNull sink: InlayHintsSink
    ): InlayHintsCollector? {
        if (!settings.literalKindHints) {
            return null
        }
        val hints = MondInlayHintComputer.literalKindHints(file)
        return object : FactoryInlayHintsCollector(editor) {
            override fun collect(
                @NotNull element: PsiElement,
                @NotNull currentEditor: Editor,
                @NotNull currentSink: InlayHintsSink
            ): Boolean {
                if (element !is PsiFile) {
                    return true
                }
                for (hint in hints) {
                    // 四参重载：三参 addInlineElement 在 2026.3 已废弃
                    currentSink.addInlineElement(
                        hint.offset(),
                        false,
                        factory.smallText(hint.text()),
                        false
                    )
                }
                return true
            }
        }
    }

    @NotNull
    override fun createConfigurable(@NotNull settings: Settings): ImmediateConfigurable {
        return object : ImmediateConfigurable {
            @NotNull
            override fun createComponent(@NotNull listener: ChangeListener): JComponent {
                val checkbox = JCheckBox(MondI18n.message("hints.literal.checkbox"), settings.literalKindHints)
                checkbox.addActionListener {
                    settings.literalKindHints = checkbox.isSelected
                    listener.settingsChanged()
                }
                val panel = JPanel(BorderLayout())
                panel.add(checkbox, BorderLayout.NORTH)
                return panel
            }

            override val mainCheckboxText: String
                get() = MondI18n.message("hints.literal.checkbox")
        }
    }
}
