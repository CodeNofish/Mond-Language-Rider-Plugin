package cool.nofish.mondlanguage.templates;

import com.intellij.codeInsight.template.TemplateActionContext;
import com.intellij.codeInsight.template.TemplateContextType;
import com.intellij.psi.PsiFile;
import cool.nofish.mondlanguage.MondLanguage;
import org.jetbrains.annotations.NotNull;

/**
 * Template context limited to Mond files. Using a dedicated context avoids depending on the
 * platform's generic "other" context and keeps the templates selectable only where they parse.
 */
public final class MondTemplateContextType extends TemplateContextType {

    public static final String CONTEXT_ID = "MOND";

    public MondTemplateContextType() {
        super(CONTEXT_ID, "Mond");
    }

    @Override
    public boolean isInContext(@NotNull TemplateActionContext templateActionContext) {
        PsiFile file = templateActionContext.getFile();
        return file.getLanguage().is(MondLanguage.INSTANCE);
    }
}
