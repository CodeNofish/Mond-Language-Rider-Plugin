package cool.nofish.mondlanguage.templates;

import com.intellij.codeInsight.template.postfix.templates.PostfixTemplate;
import com.intellij.codeInsight.template.postfix.templates.PostfixTemplateProvider;
import com.intellij.openapi.editor.Editor;
import com.intellij.psi.PsiFile;
import org.jetbrains.annotations.NotNull;

import java.util.Set;

/**
 * Postfix completions for Mond: `expr.printLn`, `expr.print` and `expr.not`.
 */
public final class MondPostfixTemplateProvider implements PostfixTemplateProvider {

    private final Set<PostfixTemplate> templates = Set.of(
            new MondWrapPostfixTemplate("printLn", "printLn(expr)", "printLn($EXPR$)", this),
            new MondWrapPostfixTemplate("print", "print(expr)", "print($EXPR$)", this),
            new MondWrapPostfixTemplate("not", "!(expr)", "!($EXPR$)", this)
    );

    @Override
    public @NotNull Set<PostfixTemplate> getTemplates() {
        return templates;
    }

    @Override
    public boolean isTerminalSymbol(char currentChar) {
        return currentChar == '.';
    }

    @Override
    public void preExpand(@NotNull PsiFile file, @NotNull Editor editor) {
    }

    @Override
    public void afterExpand(@NotNull PsiFile file, @NotNull Editor editor) {
    }

    @Override
    public @NotNull PsiFile preCheck(@NotNull PsiFile copyFile, @NotNull Editor realEditor,
                                     int currentOffset) {
        return copyFile;
    }
}
