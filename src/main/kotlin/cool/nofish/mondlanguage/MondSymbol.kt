package cool.nofish.mondlanguage

import com.intellij.psi.PsiElement

class MondSymbol(
    private val symbolName: String,
    private val symbolKind: Kind,
    private val symbolDeclaration: PsiElement?,
    private val symbolExported: Boolean,
    private val symbolTarget: PsiElement?,
    private val symbolReadOnly: Boolean,
    private val symbolGlobal: Boolean,
    private val symbolArgument: Boolean,
    private val symbolSourceOrder: Int
) {
    enum class Kind {
        VAR, CONST, FUNCTION, SEQ, PARAMETER, GLOBAL, IMPORT_BINDING, MODULE, BUILTIN, UDO,
        DESTRUCTURED_BINDING
    }

    constructor(
        name: String,
        kind: Kind,
        declaration: PsiElement?,
        exported: Boolean,
        target: PsiElement?
    ) : this(
        name,
        kind,
        declaration,
        exported,
        target,
        defaultReadOnly(kind),
        kind == Kind.GLOBAL,
        kind == Kind.PARAMETER,
        sourceOrder(declaration)
    )

    fun name(): String = symbolName

    fun kind(): Kind = symbolKind

    fun declaration(): PsiElement? = symbolDeclaration

    fun exported(): Boolean = symbolExported

    fun target(): PsiElement? = symbolTarget

    fun readOnly(): Boolean = symbolReadOnly

    fun global(): Boolean = symbolGlobal

    fun argument(): Boolean = symbolArgument

    fun sourceOrder(): Int = symbolSourceOrder

    fun withFlags(newReadOnly: Boolean, newGlobal: Boolean, newArgument: Boolean): MondSymbol =
        MondSymbol(
            symbolName, symbolKind, symbolDeclaration, symbolExported, symbolTarget,
            newReadOnly, newGlobal, newArgument, symbolSourceOrder
        )

    fun navigationElement(): PsiElement? = symbolTarget ?: symbolDeclaration

    companion object {
        @JvmStatic
        fun builtin(name: String): MondSymbol = MondSymbol(name, Kind.BUILTIN, null, false, null)

        @JvmStatic
        fun of(declaration: PsiElement, kind: Kind, exported: Boolean): MondSymbol {
            val name = MondUtil.nameOf(declaration)
            return MondSymbol(name ?: declaration.getText(), kind, declaration, exported, declaration)
        }

        @JvmStatic
        fun of(
            declaration: PsiElement,
            kind: Kind,
            exported: Boolean,
            readOnly: Boolean,
            global: Boolean,
            argument: Boolean
        ): MondSymbol {
            val name = MondUtil.nameOf(declaration)
            return MondSymbol(
                name ?: declaration.getText(), kind, declaration, exported, declaration,
                readOnly, global, argument, sourceOrder(declaration)
            )
        }

        private fun defaultReadOnly(kind: Kind): Boolean =
            kind == Kind.CONST || kind == Kind.FUNCTION || kind == Kind.SEQ ||
                kind == Kind.GLOBAL || kind == Kind.IMPORT_BINDING || kind == Kind.MODULE

        private fun sourceOrder(declaration: PsiElement?): Int =
            if (declaration == null || declaration.getTextRange() == null) {
                -1
            } else {
                declaration.getTextRange().getStartOffset()
            }
    }
}
