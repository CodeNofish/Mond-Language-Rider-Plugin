package cool.nofish.mondlanguage.highlighting

import com.intellij.psi.PsiElement
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.MondScopeResolver
import cool.nofish.mondlanguage.MondSymbol
import cool.nofish.mondlanguage.MondUtil
import cool.nofish.mondlanguage.psi.MondDecorator
import cool.nofish.mondlanguage.psi.MondTypes

/**
 * Classifies identifier leaves for semantic highlighting. Pure function so the mapping can be
 * unit tested without an editor.
 */
object MondSemanticRoles {
    enum class Role {
        LOCAL_VARIABLE,
        PARAMETER,
        IMPORT_BINDING,
        CONST_DECLARATION,
        BUILTIN,
        DECORATOR,
        HOST_GLOBAL,
        NONE
    }

    @JvmStatic
    fun roleOf(identifier: PsiElement): Role {
        if (identifier.getNode() == null || identifier.getFirstChild() != null) {
            return Role.NONE
        }
        if (identifier.getNode().getElementType() != MondTypes.IDENTIFIER) {
            return Role.NONE
        }
        if (identifier.getTextLength() == 0 || MondUtil.isMemberAccess(identifier) ||
            MondUtil.isObjectKey(identifier) || MondUtil.isModuleName(identifier)
        ) {
            return Role.NONE
        }
        if (PsiTreeUtil.getParentOfType(identifier, MondDecorator::class.java, false) != null) {
            return Role.DECORATOR
        }
        val declarationRole = declarationRole(identifier)
        if (declarationRole != null) {
            return declarationRole
        }
        val symbols = MondScopeResolver.resolve(identifier, identifier.getText())
        for (symbol in symbols) {
            if (symbol.global()) {
                return Role.HOST_GLOBAL
            }
            val role = symbolRole(symbol.kind())
            if (role != Role.NONE) {
                return role
            }
        }
        return Role.NONE
    }

    private fun declarationRole(identifier: PsiElement): Role? {
        if (!MondUtil.isDeclarationName(identifier)) {
            return null
        }
        val declaration = identifier.getParent()
        if (declaration == null || declaration.getNode() == null) {
            return Role.NONE
        }
        val type = declaration.getNode().getElementType()
        if (type == MondTypes.PARAMETER) {
            return Role.PARAMETER
        }
        if (type == MondTypes.CONST_BINDING) {
            return Role.CONST_DECLARATION
        }
        if (type == MondTypes.NAMED_BINDING) {
            val owner = declaration.getParent()
            if (owner != null && owner.getNode() != null) {
                val ownerType = owner.getNode().getElementType()
                if (ownerType == MondTypes.DESTRUCT_FIELD) {
                    return if (MondUtil.isImportBindingName(identifier)) Role.IMPORT_BINDING else Role.LOCAL_VARIABLE
                }
                if (ownerType == MondTypes.DECLARE_GLOBALS_STATEMENT) {
                    return Role.HOST_GLOBAL
                }
            }
            return Role.LOCAL_VARIABLE
        }
        if (type == MondTypes.VAR_BINDING || type == MondTypes.SWITCH_BINDING) {
            return Role.LOCAL_VARIABLE
        }
        return Role.NONE
    }

    private fun symbolRole(kind: MondSymbol.Kind): Role = when (kind) {
        MondSymbol.Kind.PARAMETER -> Role.PARAMETER
        MondSymbol.Kind.CONST, MondSymbol.Kind.GLOBAL -> Role.CONST_DECLARATION
        MondSymbol.Kind.IMPORT_BINDING, MondSymbol.Kind.MODULE, MondSymbol.Kind.UDO -> Role.IMPORT_BINDING
        MondSymbol.Kind.BUILTIN -> Role.BUILTIN
        MondSymbol.Kind.VAR, MondSymbol.Kind.FUNCTION, MondSymbol.Kind.SEQ,
        MondSymbol.Kind.DESTRUCTURED_BINDING -> Role.LOCAL_VARIABLE
    }
}
