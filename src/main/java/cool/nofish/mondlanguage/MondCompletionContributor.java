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
import com.intellij.psi.util.PsiTreeUtil;
import com.intellij.util.ProcessingContext;
import cool.nofish.mondlanguage.completion.MondCompletionContext;
import cool.nofish.mondlanguage.completion.MondLibrarySymbols;
import cool.nofish.mondlanguage.completion.MondMemberResolver;
import cool.nofish.mondlanguage.psi.MondFromImportStatement;
import cool.nofish.mondlanguage.psi.MondModuleReference;
import org.jetbrains.annotations.NotNull;

import javax.swing.Icon;
import java.util.LinkedHashSet;
import java.util.Set;

/**
 * Context aware completion. Every caret position is classified once by {@link MondCompletionContext}
 * and only the candidates that belong there are produced, so keyword noise never leaks into member or
 * decorator positions.
 */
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
                        switch (MondCompletionContext.detect(position)) {
                            case NONE -> {
                            }
                            case MODULE_REFERENCE -> completeModules(position, result);
                            case IMPORT_BINDING -> completeImportBindings(position, result);
                            case MEMBER -> completeMembers(position, result);
                            case DECORATOR -> completeDecorators(position, result);
                            case OBJECT_KEY -> completeObjectKeys(position, result);
                            case CALL_ARGUMENT -> completeCallArguments(position, result);
                            case GENERAL -> completeGeneral(position, result);
                        }
                    }
                });
    }

    /** Statement and expression position: the full keyword, constant, built-in and symbol set. */
    private static void completeGeneral(@NotNull PsiElement position, @NotNull CompletionResultSet result) {
        Set<String> seen = new LinkedHashSet<>();
        for (String keyword : MondUtil.keywords()) {
            add(result, seen, keyword, "keyword", MondIcons.FILE);
        }
        for (String constant : MondUtil.constants()) {
            add(result, seen, constant, "constant", MondIcons.FILE);
        }
        for (String builtin : MondUtil.builtins(position.getProject())) {
            add(result, seen, builtin, "built-in", MondIcons.FUNCTION);
        }
        addSymbols(position, result, seen);
    }

    /**
     * Call argument position: callable symbols plus constants and scoped variables, because variables may
     * hold functions and literal arguments are common.
     */
    private static void completeCallArguments(@NotNull PsiElement position, @NotNull CompletionResultSet result) {
        Set<String> seen = new LinkedHashSet<>();
        for (MondSymbol symbol : MondScopeResolver.visibleSymbols(position)) {
            addSymbol(result, seen, symbol);
        }
        for (String constant : MondUtil.constants()) {
            add(result, seen, constant, "constant", MondIcons.FILE);
        }
        for (String builtin : MondUtil.builtins(position.getProject())) {
            add(result, seen, builtin, "built-in", MondIcons.FUNCTION);
        }
    }

    /** Decorator position: only resolvable functions and sequences. */
    private static void completeDecorators(@NotNull PsiElement position, @NotNull CompletionResultSet result) {
        Set<String> seen = new LinkedHashSet<>();
        for (MondSymbol symbol : MondScopeResolver.visibleSymbols(position)) {
            if (!MondUtil.isCallable(symbol)) continue;
            addSymbol(result, seen, symbol);
        }
        for (String builtin : MondUtil.builtins(position.getProject())) {
            if (!MondLibrarySymbols.isCallableBuiltin(builtin)) continue;
            add(result, seen, builtin, "built-in", MondIcons.FUNCTION);
        }
    }

    /** Object initializer key or string index: the documented meta methods. */
    private static void completeObjectKeys(@NotNull PsiElement position, @NotNull CompletionResultSet result) {
        Set<String> seen = new LinkedHashSet<>();
        for (String metaMethod : MondLibrarySymbols.metaMethods()) {
            add(result, seen, metaMethod, "metamethod", MondIcons.FUNCTION);
        }
    }

    /** Member position: module exports, library namespaces, object fields and value members only. */
    private static void completeMembers(@NotNull PsiElement position, @NotNull CompletionResultSet result) {
        Set<String> seen = new LinkedHashSet<>();
        for (MondMemberResolver.Member member : MondMemberResolver.members(position)) {
            if (!seen.add(member.name())) continue;
            result.addElement(LookupElementBuilder.create(member.name())
                    .withIcon(iconFor(member.kind()))
                    .withTypeText(member.typeText(), true));
        }
    }

    private static void completeModules(@NotNull PsiElement position, @NotNull CompletionResultSet result) {
        Set<String> seen = new LinkedHashSet<>();
        for (PsiFile file : MondModuleIndex.listModules(position)) {
            String name = MondModuleIndex.normalizeModuleName(file.getName());
            int dot = name.lastIndexOf('.');
            if (dot > 0) name = name.substring(0, dot);
            add(result, seen, name, "module", MondIcons.FILE);
        }
    }

    private static void completeImportBindings(@NotNull PsiElement position, @NotNull CompletionResultSet result) {
        MondFromImportStatement statement = PsiTreeUtil.getParentOfType(position, MondFromImportStatement.class);
        MondModuleReference reference = statement == null ? null
                : PsiTreeUtil.findChildOfType(statement, MondModuleReference.class);
        if (reference == null) return;
        Set<String> seen = new LinkedHashSet<>();
        for (PsiFile module : MondModuleIndex.resolveModule(position, MondModuleIndex.moduleName(reference))) {
            for (MondSymbol symbol : MondModuleIndex.exportedSymbols(module)) {
                add(result, seen, symbol.name(), "export", iconFor(symbol.kind()));
            }
        }
    }

    private static void addSymbols(@NotNull PsiElement position, @NotNull CompletionResultSet result,
                                   @NotNull Set<String> seen) {
        for (MondSymbol symbol : MondScopeResolver.visibleSymbols(position)) {
            addSymbol(result, seen, symbol);
        }
    }

    private static void addSymbol(@NotNull CompletionResultSet result, @NotNull Set<String> seen,
                                  @NotNull MondSymbol symbol) {
        add(result, seen, symbol.name(), typeText(symbol), iconFor(symbol.kind()));
    }

    private static void add(@NotNull CompletionResultSet result, @NotNull Set<String> seen,
                            @NotNull String name, @NotNull String type, @NotNull Icon icon) {
        if (seen.add(name)) {
            result.addElement(LookupElementBuilder.create(name).withIcon(icon).withTypeText(type, true));
        }
    }

    @NotNull
    private static String typeText(@NotNull MondSymbol symbol) {
        return switch (symbol.kind()) {
            case FUNCTION -> "fun";
            case SEQ -> "seq";
            case UDO -> "udo";
            case CONST -> "const";
            case PARAMETER -> "parameter";
            case IMPORT_BINDING -> "import";
            case MODULE -> "module";
            case BUILTIN -> "built-in";
            case DESTRUCTURED_BINDING -> "binding";
            default -> "var";
        };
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
