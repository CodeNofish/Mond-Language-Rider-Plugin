package cool.nofish.mondlanguage.templates;

import com.intellij.codeInsight.template.postfix.templates.PostfixTemplateExpressionSelector;
import com.intellij.codeInsight.template.postfix.templates.PostfixTemplateProvider;
import com.intellij.codeInsight.template.postfix.templates.StringBasedPostfixTemplate;
import com.intellij.openapi.editor.Document;
import com.intellij.psi.PsiComment;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.tree.TokenSet;
import com.intellij.util.Function;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

import java.util.List;

/**
 * Postfix template that wraps the expression in front of `.key` with a fixed call/operator text.
 * The selector is language specific because Mond expressions are flattened into a single
 * {@code EXPRESSION} node, so the platform's generic selectors cannot be reused.
 */
public final class MondWrapPostfixTemplate extends StringBasedPostfixTemplate {

    private static final TokenSet WRAPPABLE = TokenSet.create(
            MondTypes.EXPRESSION,
            MondTypes.OBJECT_INITIALIZER,
            MondTypes.ARRAY_INITIALIZER
    );

    private static final PostfixTemplateExpressionSelector SELECTOR = new PostfixTemplateExpressionSelector() {
        @Override
        public boolean hasExpression(@NotNull PsiElement element, @NotNull Document document, int offset) {
            return !getExpressions(element, document, offset).isEmpty();
        }

        @Override
        public @NotNull List<PsiElement> getExpressions(@NotNull PsiElement element, @NotNull Document document,
                                                       int offset) {
            PsiElement expression = expressionBefore(element, document, offset);
            return expression == null ? List.of() : List.of(expression);
        }

        @Override
        public @NotNull Function<PsiElement, String> getRenderer() {
            return new Function<>() {
                @Override
                public String fun(PsiElement psiElement) {
                    return psiElement.getText();
                }
            };
        }
    };

    private final String templateText;

    public MondWrapPostfixTemplate(@NotNull String name, @NotNull String example, @NotNull String templateText,
                                   @NotNull PostfixTemplateProvider provider) {
        super(name, example, SELECTOR, provider);
        this.templateText = templateText;
    }

    @Override
    public String getTemplateString(@NotNull PsiElement element) {
        return templateText;
    }

    @Override
    protected boolean shouldReformat() {
        return true;
    }

    /**
     * Locates the expression that ends right before the postfix dot. The offset passed by the
     * platform differs between calls (dot offset or caret offset), so both layouts are handled.
     */
    private static PsiElement expressionBefore(@NotNull PsiElement element, @NotNull Document document, int offset) {
        PsiFile file = element.getContainingFile();
        if (file == null) {
            return null;
        }
        int exprEnd = expressionEnd(document, offset);
        if (exprEnd <= 0) {
            return null;
        }
        CharSequence chars = document.getCharsSequence();
        int index = exprEnd - 1;
        while (index >= 0 && Character.isWhitespace(chars.charAt(index))) {
            index--;
        }
        if (index < 0) {
            return null;
        }
        PsiElement leaf = file.findElementAt(index);
        if (leaf == null || leaf.getNode() == null || leaf instanceof PsiComment) {
            return null;
        }
        IElementType leafType = leaf.getNode().getElementType();
        if (leafType == MondTypes.STRING || leafType == MondTypes.LINE_COMMENT
                || leafType == MondTypes.BLOCK_COMMENT) {
            return null;
        }
        PsiElement expression = leaf;
        while (true) {
            PsiElement parent = expression.getParent();
            if (parent == null || parent instanceof PsiFile || parent.getNode() == null) {
                break;
            }
            if (parent.getTextRange().getEndOffset() != index + 1) {
                break;
            }
            if (!WRAPPABLE.contains(parent.getNode().getElementType())) {
                break;
            }
            expression = parent;
        }
        return expression;
    }

    private static int expressionEnd(@NotNull Document document, int offset) {
        CharSequence chars = document.getCharsSequence();
        int length = chars.length();
        int position = Math.max(0, Math.min(offset, length));
        if (position < length && chars.charAt(position) == '.') {
            return position;
        }
        if (position > 0 && chars.charAt(position - 1) == '.') {
            return position - 1;
        }
        int probe = position;
        while (probe > 0 && isWordChar(chars.charAt(probe - 1))) {
            probe--;
        }
        if (probe > 0 && chars.charAt(probe - 1) == '.') {
            return probe - 1;
        }
        return -1;
    }

    private static boolean isWordChar(char c) {
        return Character.isLetterOrDigit(c) || c == '_';
    }
}
