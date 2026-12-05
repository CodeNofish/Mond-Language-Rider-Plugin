package cool.nofish.mondlanguage.templates

import com.intellij.codeInsight.template.postfix.templates.PostfixTemplateExpressionSelector
import com.intellij.codeInsight.template.postfix.templates.PostfixTemplateProvider
import com.intellij.codeInsight.template.postfix.templates.StringBasedPostfixTemplate
import com.intellij.openapi.editor.Document
import com.intellij.psi.PsiComment
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.tree.IElementType
import com.intellij.psi.tree.TokenSet
import com.intellij.util.Function
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull

/**
 * Postfix template that wraps the expression in front of `.key` with a fixed call/operator text.
 * The selector is language specific because Mond expressions are flattened into a single
 * `EXPRESSION` node, so the platform's generic selectors cannot be reused.
 */
class MondWrapPostfixTemplate(
    @NotNull name: String,
    @NotNull example: String,
    @NotNull templateTextValue: String,
    @NotNull provider: PostfixTemplateProvider
) : StringBasedPostfixTemplate(name, example, SELECTOR, provider) {

    private val templateText: String = templateTextValue

    override fun getTemplateString(@NotNull element: PsiElement): String = templateText

    protected override fun shouldReformat(): Boolean = true

    companion object {
        private val WRAPPABLE: TokenSet = TokenSet.create(
            MondTypes.EXPRESSION,
            MondTypes.OBJECT_INITIALIZER,
            MondTypes.ARRAY_INITIALIZER
        )

        private val SELECTOR: PostfixTemplateExpressionSelector = object : PostfixTemplateExpressionSelector {
            override fun hasExpression(
                @NotNull element: PsiElement,
                @NotNull document: Document,
                offset: Int
            ): Boolean = getExpressions(element, document, offset).isNotEmpty()

            @NotNull
            override fun getExpressions(
                @NotNull element: PsiElement,
                @NotNull document: Document,
                offset: Int
            ): List<PsiElement> {
                val expression = expressionBefore(element, document, offset)
                return if (expression == null) emptyList() else listOf(expression)
            }

            @NotNull
            override fun getRenderer(): Function<PsiElement, String> = Function { psiElement -> psiElement.getText() }
        }

        /**
         * Locates the expression that ends right before the postfix dot. The offset passed by the
         * platform differs between calls (dot offset or caret offset), so both layouts are handled.
         */
        private fun expressionBefore(
            @NotNull element: PsiElement,
            @NotNull document: Document,
            offset: Int
        ): PsiElement? {
            val file = element.getContainingFile() ?: return null
            val exprEnd = expressionEnd(document, offset)
            if (exprEnd <= 0) {
                return null
            }
            val chars = document.getCharsSequence()
            var index = exprEnd - 1
            while (index >= 0 && Character.isWhitespace(chars[index])) {
                index--
            }
            if (index < 0) {
                return null
            }
            val leaf = file.findElementAt(index) ?: return null
            if (leaf.getNode() == null || leaf is PsiComment) {
                return null
            }
            val leafType: IElementType = leaf.getNode().getElementType()
            if (leafType === MondTypes.STRING || leafType === MondTypes.LINE_COMMENT
                || leafType === MondTypes.BLOCK_COMMENT
            ) {
                return null
            }
            var expression = leaf
            while (true) {
                val parent = expression.getParent() ?: break
                if (parent is PsiFile || parent.getNode() == null) {
                    break
                }
                if (parent.getTextRange().getEndOffset() != index + 1) {
                    break
                }
                if (!WRAPPABLE.contains(parent.getNode().getElementType())) {
                    break
                }
                expression = parent
            }
            return expression
        }

        private fun expressionEnd(@NotNull document: Document, offset: Int): Int {
            val chars = document.getCharsSequence()
            val length = chars.length
            val position = maxOf(0, minOf(offset, length))
            if (position < length && chars[position] == '.') {
                return position
            }
            if (position > 0 && chars[position - 1] == '.') {
                return position - 1
            }
            var probe = position
            while (probe > 0 && isWordChar(chars[probe - 1])) {
                probe--
            }
            if (probe > 0 && chars[probe - 1] == '.') {
                return probe - 1
            }
            return -1
        }

        private fun isWordChar(c: Char): Boolean = Character.isLetterOrDigit(c) || c == '_'
    }
}
