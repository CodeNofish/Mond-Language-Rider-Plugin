package cool.nofish.mondlanguage.formatting;

import com.intellij.formatting.FormattingContext;
import com.intellij.formatting.FormattingModel;
import com.intellij.formatting.FormattingModelBuilder;
import com.intellij.formatting.FormattingModelProvider;
import org.jetbrains.annotations.NotNull;

/**
 * Entry point for {@code Code | Reformat Code} on Mond files.
 */
public final class MondFormattingModelBuilder implements FormattingModelBuilder {

    @Override
    public @NotNull FormattingModel createModel(@NotNull FormattingContext context) {
        return FormattingModelProvider.createFormattingModelForPsiFile(
                context.getContainingFile(),
                new MondBlock(context.getNode(), null, null, context.getCodeStyleSettings()),
                context.getCodeStyleSettings());
    }
}
