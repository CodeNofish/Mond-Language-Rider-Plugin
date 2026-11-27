package cool.nofish.mondlanguage;

import com.intellij.codeInsight.completion.CompletionContributor;
import com.intellij.codeInsight.completion.CompletionParameters;
import com.intellij.codeInsight.completion.CompletionProvider;
import com.intellij.codeInsight.completion.CompletionResultSet;
import com.intellij.codeInsight.completion.CompletionType;
import com.intellij.codeInsight.lookup.LookupElementBuilder;
import com.intellij.patterns.PlatformPatterns;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.TokenType;
import com.intellij.psi.util.PsiTreeUtil;
import com.intellij.util.ProcessingContext;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

public class MondCompletionContributor extends CompletionContributor {
    public MondCompletionContributor() {
        extend(CompletionType.BASIC,
                PlatformPatterns.psiElement().withLanguage(MondLanguage.INSTANCE),
                new CompletionProvider<>() {
                    @Override
                    protected void addCompletions(@NotNull CompletionParameters parameters,
                                                  @NotNull ProcessingContext context,
                                                  @NotNull CompletionResultSet result) {
                        PsiElement position = parameters.getPosition();
                        if (isInCommentOrString(position)) return;

                        PsiFile file = position.getContainingFile();
                        for (String keyword : MondUtil.keywords()) {
                            result.addElement(LookupElementBuilder.create(keyword)
                                    .withIcon(MondIcons.FILE)
                                    .withTypeText("keyword", true));
                        }
                        for (String constant : MondUtil.constants()) {
                            result.addElement(LookupElementBuilder.create(constant)
                                    .withIcon(MondIcons.FILE)
                                    .withTypeText("constant", true));
                        }
                        for (String builtin : MondUtil.builtins()) {
                            result.addElement(LookupElementBuilder.create(builtin)
                                    .withIcon(MondIcons.FUNCTION)
                                    .withTypeText("built-in", true));
                        }
                        if (file != null) {
                            for (String name : MondUtil.allCompletionNames(file)) {
                                result.addElement(LookupElementBuilder.create(name)
                                        .withIcon(MondIcons.VARIABLE)
                                        .withTypeText("symbol", true));
                            }
                        }
                    }
                });
    }

    private static boolean isInCommentOrString(@NotNull PsiElement position) {
        PsiElement leaf = PsiTreeUtil.prevVisibleLeaf(position);
        if (leaf == null) leaf = position;
        com.intellij.psi.tree.IElementType type = leaf.getNode().getElementType();
        return type == MondTypes.LINE_COMMENT
                || type == MondTypes.BLOCK_COMMENT
                || type == MondTypes.STRING
                || type == TokenType.WHITE_SPACE && isCommentContext(position);
    }

    private static boolean isCommentContext(@NotNull PsiElement position) {
        PsiElement parent = position.getParent();
        return parent != null && (parent.getNode().getElementType() == MondTypes.LINE_COMMENT
                || parent.getNode().getElementType() == MondTypes.BLOCK_COMMENT);
    }
}
