package cool.nofish.mondlanguage.formatting

import com.intellij.psi.codeStyle.CodeStyleConfigurable
import com.intellij.psi.codeStyle.CodeStyleSettings
import com.intellij.ui.JBIntSpinner
import com.intellij.util.ui.FormBuilder
import javax.swing.JCheckBox
import javax.swing.JComponent
import javax.swing.JPanel

/**
 * Small panel with Mond specific formatting options. Standard indentation, spacing and wrapping
 * options are provided by [MondLanguageCodeStyleSettingsProvider].
 */
class MondCodeStyleConfigurable(settings: CodeStyleSettings) : CodeStyleConfigurable {
    private var mySettings: CodeStyleSettings = settings
    private var mySpaceInsideObjectBraces: JCheckBox? = null
    private var myBlankLines: JBIntSpinner? = null
    private var myPanel: JPanel? = null

    override fun getDisplayName(): String = "Mond"

    override fun getHelpTopic(): String? = null

    override fun createComponent(): JComponent {
        if (myPanel == null) {
            mySpaceInsideObjectBraces = JCheckBox("Space inside object braces: { a: 1 }")
            myBlankLines = JBIntSpinner(1, 0, 5)
            myBlankLines?.toolTipText = "Blank lines between top level declarations"
            myPanel = FormBuilder.createFormBuilder()
                .addComponent(mySpaceInsideObjectBraces!!)
                .addLabeledComponent("Blank lines between top level declarations:", myBlankLines!!)
                .addComponentFillVertically(JPanel(), 0)
                .panel
        }
        return myPanel!!
    }

    private fun mond(): MondCodeStyleSettings =
        mySettings.getCustomSettings(MondCodeStyleSettings::class.java)

    override fun isModified(): Boolean {
        if (myPanel == null) {
            return false
        }
        val settings = mond()
        return mySpaceInsideObjectBraces!!.isSelected != settings.SPACE_INSIDE_OBJECT_BRACES ||
            (myBlankLines!!.value as Number).toInt() != settings.BLANK_LINES_BETWEEN_TOP_LEVEL_DECLARATIONS
    }

    override fun apply(settings: CodeStyleSettings) {
        mySettings = settings
        apply()
    }

    override fun reset(settings: CodeStyleSettings) {
        mySettings = settings
        reset()
    }

    override fun apply() {
        if (myPanel == null) {
            return
        }
        val settings = mond()
        settings.SPACE_INSIDE_OBJECT_BRACES = mySpaceInsideObjectBraces!!.isSelected
        settings.BLANK_LINES_BETWEEN_TOP_LEVEL_DECLARATIONS = (myBlankLines!!.value as Number).toInt()
    }

    override fun reset() {
        if (myPanel == null) {
            return
        }
        val settings = mond()
        mySpaceInsideObjectBraces!!.isSelected = settings.SPACE_INSIDE_OBJECT_BRACES
        myBlankLines!!.value = settings.BLANK_LINES_BETWEEN_TOP_LEVEL_DECLARATIONS
    }

    override fun disposeUIResources() {
        myPanel = null
        mySpaceInsideObjectBraces = null
        myBlankLines = null
    }
}
