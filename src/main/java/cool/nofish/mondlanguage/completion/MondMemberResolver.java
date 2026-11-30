package cool.nofish.mondlanguage.completion;

import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import cool.nofish.mondlanguage.MondModuleIndex;
import cool.nofish.mondlanguage.MondScopeResolver;
import cool.nofish.mondlanguage.MondSymbol;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;

/**
 * Single source of truth for what can follow {@code obj.}.
 *
 * <p>Both completion and {@link cool.nofish.mondlanguage.MondReference} go through this class, so the names
 * offered by the lookup are exactly the names that resolve. Sources, in priority order: module exports,
 * library namespace members, object shape fields, then the universal value members of the qualifier kind.
 */
public final class MondMemberResolver {
    public record Member(@NotNull String name, @NotNull MondSymbol.Kind kind,
                         @Nullable PsiElement declaration, @NotNull String typeText) {
    }

    /** Members that are properties rather than functions, see the library docs. */
    private static final Set<String> CONSTANT_MEMBERS = Set.of("PI", "E", "length");

    private MondMemberResolver() {
    }

    /** Members of the expression the caret follows, i.e. of {@code obj} in {@code obj.<caret>}. */
    @NotNull
    public static List<Member> members(@NotNull PsiElement position) {
        Map<String, Member> members = new LinkedHashMap<>();
        String qualifier = MondCompletionContext.qualifierText(position);
        collectModuleAndNamespace(members, position, qualifier);

        MondObjectShape.Shape shape = MondObjectShape.of(MondCompletionContext.qualifierLeaf(position));
        for (Map.Entry<String, PsiElement> entry : shape.declarations().entrySet()) {
            members.putIfAbsent(entry.getKey(),
                    new Member(entry.getKey(), MondSymbol.Kind.VAR, entry.getValue(), "field"));
        }
        for (String member : MondLibrarySymbols.allMembers(shape.kind())) {
            members.putIfAbsent(member, valueMember(member));
        }
        return List.copyOf(members.values());
    }

    private static void collectModuleAndNamespace(@NotNull Map<String, Member> members,
                                                  @NotNull PsiElement position, @Nullable String qualifier) {
        if (qualifier == null) return;
        for (MondSymbol symbol : MondScopeResolver.resolve(position, qualifier)) {
            if (symbol.kind() != MondSymbol.Kind.MODULE || !(symbol.target() instanceof PsiFile module)) continue;
            for (MondSymbol exported : MondModuleIndex.exportedSymbols(module)) {
                members.putIfAbsent(exported.name(),
                        new Member(exported.name(), exported.kind(), exported.navigationElement(), "export"));
            }
        }
        if (!MondLibrarySymbols.isNamespace(qualifier)) return;
        for (String member : MondLibrarySymbols.namespaceMembers(qualifier)) {
            members.putIfAbsent(member, valueMember(member));
        }
    }

    @NotNull
    private static Member valueMember(@NotNull String name) {
        MondSymbol.Kind kind = CONSTANT_MEMBERS.contains(name) ? MondSymbol.Kind.CONST : MondSymbol.Kind.FUNCTION;
        return new Member(name, kind, null, "member");
    }
}
