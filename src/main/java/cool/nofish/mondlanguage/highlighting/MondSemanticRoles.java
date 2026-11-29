package cool.nofish.mondlanguage.highlighting;

import com.intellij.psi.PsiElement;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.MondScopeResolver;
import cool.nofish.mondlanguage.MondSymbol;
import cool.nofish.mondlanguage.MondUtil;
import cool.nofish.mondlanguage.psi.MondDecorator;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

import java.util.List;

/**
 * Classifies identifier leaves for semantic highlighting. Pure function so the mapping can be
 * unit tested without an editor.
 */
public final class MondSemanticRoles {

    public enum Role {
        LOCAL_VARIABLE,
        PARAMETER,
        IMPORT_BINDING,
        CONST_DECLARATION,
        BUILTIN,
        DECORATOR,
        HOST_GLOBAL,
        NONE
    }

    private MondSemanticRoles() {
    }

    public static @NotNull Role roleOf(@NotNull PsiElement identifier) {
        if (identifier.getNode() == null || identifier.getFirstChild() != null) {
            return Role.NONE;
        }
        if (identifier.getNode().getElementType() != MondTypes.IDENTIFIER) {
            return Role.NONE;
        }
        if (identifier.getTextLength() == 0
                || MondUtil.isMemberAccess(identifier) || MondUtil.isObjectKey(identifier)
                || MondUtil.isModuleName(identifier)) {
            return Role.NONE;
        }
        if (PsiTreeUtil.getParentOfType(identifier, MondDecorator.class, false) != null) {
            return Role.DECORATOR;
        }
        Role declarationRole = declarationRole(identifier);
        if (declarationRole != null) {
            return declarationRole;
        }
        List<MondSymbol> symbols = MondScopeResolver.resolve(identifier, identifier.getText());
        for (MondSymbol symbol : symbols) {
            if (symbol.global()) {
                return Role.HOST_GLOBAL;
            }
            Role role = symbolRole(symbol.kind());
            if (role != Role.NONE) {
                return role;
            }
        }
        return Role.NONE;
    }

    private static Role declarationRole(@NotNull PsiElement identifier) {
        if (!MondUtil.isDeclarationName(identifier)) {
            return null;
        }
        PsiElement declaration = identifier.getParent();
        if (declaration == null || declaration.getNode() == null) {
            return Role.NONE;
        }
        IElementType type = declaration.getNode().getElementType();
        if (type == MondTypes.PARAMETER) {
            return Role.PARAMETER;
        }
        if (type == MondTypes.CONST_BINDING) {
            return Role.CONST_DECLARATION;
        }
        if (type == MondTypes.NAMED_BINDING) {
            PsiElement owner = declaration.getParent();
            if (owner != null && owner.getNode() != null) {
                IElementType ownerType = owner.getNode().getElementType();
                if (ownerType == MondTypes.DESTRUCT_FIELD) {
                    return MondUtil.isImportBindingName(identifier) ? Role.IMPORT_BINDING : Role.LOCAL_VARIABLE;
                }
                if (ownerType == MondTypes.DECLARE_GLOBALS_STATEMENT) {
                    return Role.HOST_GLOBAL;
                }
            }
            return Role.LOCAL_VARIABLE;
        }
        if (type == MondTypes.VAR_BINDING || type == MondTypes.SWITCH_BINDING) {
            return Role.LOCAL_VARIABLE;
        }
        return Role.NONE;
    }

    private static @NotNull Role symbolRole(@NotNull MondSymbol.Kind kind) {
        return switch (kind) {
            case PARAMETER -> Role.PARAMETER;
            case CONST, GLOBAL -> Role.CONST_DECLARATION;
            case IMPORT_BINDING, MODULE, UDO -> Role.IMPORT_BINDING;
            case BUILTIN -> Role.BUILTIN;
            case VAR, FUNCTION, SEQ, DESTRUCTURED_BINDING -> Role.LOCAL_VARIABLE;
        };
    }
}
