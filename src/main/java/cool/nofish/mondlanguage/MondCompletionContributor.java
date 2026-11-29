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
import cool.nofish.mondlanguage.psi.MondFromImportStatement;
import cool.nofish.mondlanguage.psi.MondImportBindings;
import cool.nofish.mondlanguage.psi.MondModuleReference;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

import java.util.LinkedHashSet;
import java.util.Set;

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

                        if (isModuleReference(position)) {
                            completeModules(position, result);
                            return;
                        }

                        Set<String> seen = new LinkedHashSet<>();
                        if (isImportBinding(position)) {
                            completeImportBindings(position, result, seen);
                            return;
                        }
                        if (isMemberAccess(position)) {
                            completeQualified(position, result, seen);
                        }

                        for (String keyword : MondUtil.keywords()) {
                            add(result, seen, keyword, "keyword", MondIcons.FILE);
                        }
                        for (String constant : MondUtil.constants()) {
                            add(result, seen, constant, "constant", MondIcons.FILE);
                        }
                        for (String builtin : MondUtil.builtins(position.getProject())) {
                            add(result, seen, builtin, "built-in", MondIcons.FUNCTION);
                        }
                        for (MondSymbol symbol : MondScopeResolver.visibleSymbols(position)) {
                            add(result, seen, symbol.name(), "symbol", MondIcons.VARIABLE);
                        }
                    }
                });
    }

    private static void add(@NotNull CompletionResultSet result, @NotNull Set<String> seen,
                            @NotNull String name, @NotNull String type,
                            @NotNull javax.swing.Icon icon) {
        if (seen.add(name)) {
            result.addElement(LookupElementBuilder.create(name).withIcon(icon).withTypeText(type, true));
        }
    }

    private static void completeModules(@NotNull PsiElement position, @NotNull CompletionResultSet result) {
        Set<String> seen = new LinkedHashSet<>();
        for (PsiFile file : MondModuleIndex.listModules(position)) {
            String name = MondModuleIndex.normalizeModuleName(file.getName());
            int dot = name.lastIndexOf('.');
            if (dot > 0) name = name.substring(0, dot);
            if (seen.add(name)) {
                result.addElement(LookupElementBuilder.create(name)
                        .withIcon(MondIcons.FILE).withTypeText("module", true));
            }
        }
    }

    private static void completeImportBindings(@NotNull PsiElement position, @NotNull CompletionResultSet result,
                                               @NotNull Set<String> seen) {
        MondFromImportStatement statement = PsiTreeUtil.getParentOfType(position, MondFromImportStatement.class);
        MondModuleReference reference = statement == null ? null
                : PsiTreeUtil.findChildOfType(statement, MondModuleReference.class);
        if (reference == null) return;
        for (PsiFile module : MondModuleIndex.resolveModule(position, MondModuleIndex.moduleName(reference))) {
            for (MondSymbol symbol : MondModuleIndex.exportedSymbols(module)) {
                add(result, seen, symbol.name(), "export", MondIcons.FUNCTION);
            }
        }
    }

    private static void completeQualified(@NotNull PsiElement position, @NotNull CompletionResultSet result,
                                          @NotNull Set<String> seen) {
        PsiElement dot = PsiTreeUtil.prevVisibleLeaf(position);
        if (dot == null || dot.getNode().getElementType() != MondTypes.DOT) return;
        PsiElement qualifier = PsiTreeUtil.prevVisibleLeaf(dot);
        if (qualifier == null) return;
        String qualifierName = MondModuleIndex.normalizeModuleName(qualifier.getText());
        for (MondSymbol symbol : MondScopeResolver.resolve(position, qualifierName)) {
            if (symbol.kind() != MondSymbol.Kind.MODULE || !(symbol.target() instanceof PsiFile module)) continue;
            for (MondSymbol exported : MondModuleIndex.exportedSymbols(module)) {
                add(result, seen, exported.name(), "export", MondIcons.FUNCTION);
            }
        }
    }

    private static boolean isModuleReference(@NotNull PsiElement position) {
        PsiElement parent = position.getParent();
        return parent != null && parent.getNode().getElementType() == MondTypes.MODULE_REFERENCE;
    }

    private static boolean isImportBinding(@NotNull PsiElement position) {
        return PsiTreeUtil.getParentOfType(position, MondImportBindings.class) != null;
    }

    private static boolean isMemberAccess(@NotNull PsiElement position) {
        PsiElement leaf = PsiTreeUtil.prevVisibleLeaf(position);
        return leaf != null && leaf.getNode().getElementType() == MondTypes.DOT;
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
