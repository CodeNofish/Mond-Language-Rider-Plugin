package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

public record MondSymbol(
        @NotNull String name,
        @NotNull Kind kind,
        @Nullable PsiElement declaration,
        boolean exported,
        @Nullable PsiElement target,
        boolean readOnly,
        boolean global,
        boolean argument,
        int sourceOrder
) {
    public enum Kind {
        VAR, CONST, FUNCTION, SEQ, PARAMETER, GLOBAL, IMPORT_BINDING, MODULE, BUILTIN, UDO,
        DESTRUCTURED_BINDING
    }

    public MondSymbol(@NotNull String name, @NotNull Kind kind, @Nullable PsiElement declaration,
                      boolean exported, @Nullable PsiElement target) {
        this(name, kind, declaration, exported, target, defaultReadOnly(kind), kind == Kind.GLOBAL,
                kind == Kind.PARAMETER, sourceOrder(declaration));
    }

    public static MondSymbol builtin(@NotNull String name) {
        return new MondSymbol(name, Kind.BUILTIN, null, false, null);
    }

    public static MondSymbol of(@NotNull PsiElement declaration, @NotNull Kind kind, boolean exported) {
        String name = MondUtil.nameOf(declaration);
        return new MondSymbol(name == null ? declaration.getText() : name, kind, declaration, exported, declaration);
    }

    public static MondSymbol of(@NotNull PsiElement declaration, @NotNull Kind kind, boolean exported,
                                boolean readOnly, boolean global, boolean argument) {
        String name = MondUtil.nameOf(declaration);
        return new MondSymbol(name == null ? declaration.getText() : name, kind, declaration, exported, declaration,
                readOnly, global, argument, sourceOrder(declaration));
    }

    @NotNull
    public MondSymbol withFlags(boolean newReadOnly, boolean newGlobal, boolean newArgument) {
        return new MondSymbol(name, kind, declaration, exported, target, newReadOnly, newGlobal, newArgument, sourceOrder);
    }

    @Nullable
    public PsiElement navigationElement() {
        return target != null ? target : declaration;
    }

    private static boolean defaultReadOnly(@NotNull Kind kind) {
        return kind == Kind.CONST || kind == Kind.FUNCTION || kind == Kind.SEQ
                || kind == Kind.GLOBAL || kind == Kind.IMPORT_BINDING || kind == Kind.MODULE;
    }

    private static int sourceOrder(@Nullable PsiElement declaration) {
        return declaration == null || declaration.getTextRange() == null
                ? -1 : declaration.getTextRange().getStartOffset();
    }
}
