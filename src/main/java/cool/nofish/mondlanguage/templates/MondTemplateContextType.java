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

    /** Must stay in sync with the {@code contextId} attribute of the liveTemplateContext registration. */
    public static final String CONTEXT_ID = "MOND";

    public MondTemplateContextType() {
        // 只用单参构造器：contextId 与 baseContext 由 liveTemplateContext 扩展点的
        // contextId / baseContextId 属性注入，两参与三参构造器在 2026.3 均已废弃。
        super("Mond");
    }

    @Override
    public boolean isInContext(@NotNull TemplateActionContext templateActionContext) {
        PsiFile file = templateActionContext.getFile();
        return file.getLanguage().is(MondLanguage.INSTANCE);
    }
}
