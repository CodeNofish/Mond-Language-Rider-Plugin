package cool.nofish.mondlanguage.templates

import com.intellij.codeInsight.template.TemplateActionContext
import com.intellij.codeInsight.template.TemplateContextType
import com.intellij.psi.PsiFile
import cool.nofish.mondlanguage.MondLanguage
import org.jetbrains.annotations.NotNull

/**
 * Template context limited to Mond files. Using a dedicated context avoids depending on the
 * platform's generic "other" context and keeps the templates selectable only where they parse.
 */
class MondTemplateContextType : TemplateContextType("Mond") {

    companion object {
        /** Must stay in sync with the `contextId` attribute of the liveTemplateContext registration. */
        @JvmField
        val CONTEXT_ID: String = "MOND"
    }

    override fun isInContext(@NotNull templateActionContext: TemplateActionContext): Boolean {
        val file: PsiFile = templateActionContext.getFile()
        return file.getLanguage().`is`(MondLanguage.INSTANCE)
    }
}
