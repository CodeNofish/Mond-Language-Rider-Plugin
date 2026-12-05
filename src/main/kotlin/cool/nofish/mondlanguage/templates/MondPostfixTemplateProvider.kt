package cool.nofish.mondlanguage.templates

import com.intellij.codeInsight.template.postfix.templates.PostfixTemplate
import com.intellij.codeInsight.template.postfix.templates.PostfixTemplateProvider
import com.intellij.openapi.editor.Editor
import com.intellij.psi.PsiFile
import org.jetbrains.annotations.NotNull

/**
 * Postfix completions for Mond: `expr.printLn`, `expr.print` and `expr.not`.
 */
class MondPostfixTemplateProvider : PostfixTemplateProvider {

    private val templates: Set<PostfixTemplate> = setOf(
        MondWrapPostfixTemplate("printLn", "printLn(expr)", "printLn(\$EXPR\$)", this),
        MondWrapPostfixTemplate("print", "print(expr)", "print(\$EXPR\$)", this),
        MondWrapPostfixTemplate("not", "!(expr)", "!(\$EXPR\$)", this)
    )

    @NotNull
    override fun getTemplates(): Set<PostfixTemplate> = templates

    override fun isTerminalSymbol(currentChar: Char): Boolean = currentChar == '.'

    override fun preExpand(@NotNull file: PsiFile, @NotNull editor: Editor) {
    }

    override fun afterExpand(@NotNull file: PsiFile, @NotNull editor: Editor) {
    }

    @NotNull
    override fun preCheck(
        @NotNull copyFile: PsiFile,
        @NotNull realEditor: Editor,
        currentOffset: Int
    ): PsiFile = copyFile
}
