package cool.nofish.mondlanguage.formatting

import com.intellij.formatting.FormattingContext
import com.intellij.formatting.FormattingModel
import com.intellij.formatting.FormattingModelBuilder
import com.intellij.formatting.FormattingModelProvider

class MondFormattingModelBuilder : FormattingModelBuilder {
    override fun createModel(context: FormattingContext): FormattingModel =
        FormattingModelProvider.createFormattingModelForPsiFile(
            context.getContainingFile(),
            MondBlock(context.getNode(), null, null, context.getCodeStyleSettings()),
            context.getCodeStyleSettings()
        )
}
