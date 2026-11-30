package cool.nofish.mondlanguage.completion;

import com.intellij.codeInsight.completion.CompletionContributor;
import com.intellij.codeInsight.completion.CompletionParameters;
import com.intellij.codeInsight.completion.CompletionProvider;
import com.intellij.codeInsight.completion.CompletionResultSet;
import com.intellij.codeInsight.completion.CompletionType;
import com.intellij.codeInsight.lookup.LookupElementBuilder;
import com.intellij.patterns.PlatformPatterns;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.util.ProcessingContext;
import cool.nofish.mondlanguage.MondIcons;
import cool.nofish.mondlanguage.MondLanguage;
import cool.nofish.mondlanguage.MondModuleIndex;
import cool.nofish.mondlanguage.MondScopeResolver;
import cool.nofish.mondlanguage.MondSymbol;
import cool.nofish.mondlanguage.MondUtil;
import org.jetbrains.annotations.NotNull;

import javax.swing.Icon;
import java.util.HashSet;
import java.util.LinkedHashSet;
import java.util.Set;

/**
 * Offers symbols that are exported by other modules and writes the matching {@code from ... import ...}
 * statement when the user accepts a candidate.
 *
 * <p>Only statement / expression and decorator positions are handled; member, import and object key
 * positions are owned by {@code MondCompletionContributor} and must not gain cross-module names.
 */
public class MondAutoImportContributor extends CompletionContributor {
    public MondAutoImportContributor() {
        extend(CompletionType.BASIC,
                PlatformPatterns.psiElement().withLanguage(MondLanguage.INSTANCE),
                new CompletionProvider<>() {
                    @Override
                    protected void addCompletions(@NotNull CompletionParameters parameters,
                                                  @NotNull ProcessingContext context,
                                                  @NotNull CompletionResultSet result) {
                        PsiElement position = parameters.getPosition();
                        MondCompletionContext.Kind kind = MondCompletionContext.detect(position);
                        if (kind != MondCompletionContext.Kind.GENERAL
                                && kind != MondCompletionContext.Kind.DECORATOR) {
                            return;
                        }
                        if (result.getPrefixMatcher().getPrefix().isEmpty()) return;
                        addCandidates(position, kind, result);
                    }
                });
    }

    private static void addCandidates(@NotNull PsiElement position, @NotNull MondCompletionContext.Kind kind,
                                      @NotNull CompletionResultSet result) {
        Set<String> existing = visibleNames(position);
        Set<String> seen = new LinkedHashSet<>();
        for (MondAutoImportCandidates.Candidate candidate : MondAutoImportCandidates.candidates(position)) {
            if (existing.contains(candidate.name()) || !seen.add(candidate.name())) continue;
            if (kind == MondCompletionContext.Kind.DECORATOR && !isDecoratorKind(candidate.kind())) continue;
            String moduleReference = MondModuleIndex.moduleReferenceFor(candidate.module(), position);
            if (moduleReference.isBlank()) continue;
            String symbol = candidate.name();
            PsiFile module = candidate.module();
            result.addElement(LookupElementBuilder.create(symbol)
                    .withIcon(iconFor(candidate.kind()))
                    .withTypeText("from " + moduleReference, true)
                    .withInsertHandler((insertionContext, item) ->
                            MondImportInsertion.insert(insertionContext.getFile(), symbol, moduleReference,
                                    insertionContext.getEditor())));
            if (seen.size() >= 200) return;
        }
    }

    /** Names that already resolve, are built in, or are keywords: no import needed for those. */
    @NotNull
    private static Set<String> visibleNames(@NotNull PsiElement position) {
        Set<String> names = new HashSet<>();
        for (MondSymbol symbol : MondScopeResolver.visibleSymbols(position)) {
            names.add(symbol.name());
        }
        names.addAll(MondUtil.keywords());
        names.addAll(MondUtil.constants());
        names.addAll(MondUtil.builtins(position.getProject()));
        names.addAll(MondLibrarySymbols.namespaceNames());
        return names;
    }

    private static boolean isDecoratorKind(@NotNull MondSymbol.Kind kind) {
        return kind == MondSymbol.Kind.FUNCTION || kind == MondSymbol.Kind.SEQ || kind == MondSymbol.Kind.UDO;
    }

    @NotNull
    private static Icon iconFor(@NotNull MondSymbol.Kind kind) {
        return switch (kind) {
            case FUNCTION, SEQ, UDO -> MondIcons.FUNCTION;
            case CONST -> MondIcons.CONSTANT;
            case MODULE -> MondIcons.FILE;
            default -> MondIcons.VARIABLE;
        };
    }
}
