package cool.nofish.mondlanguage.completion

import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import cool.nofish.mondlanguage.MondI18n
import cool.nofish.mondlanguage.MondModuleIndex
import cool.nofish.mondlanguage.MondScopeResolver
import cool.nofish.mondlanguage.MondSymbol

/**
 * Single source of truth for what can follow `obj.`.
 *
 * <p>Both completion and [cool.nofish.mondlanguage.MondReference] go through this class, so the names
 * offered by the lookup are exactly the names that resolve. Sources, in priority order: module exports,
 * library namespace members, object shape fields, then the universal value members of the qualifier kind.
 */
object MondMemberResolver {
    class Member(
        private val nameValue: String,
        private val kindValue: MondSymbol.Kind,
        private val declarationValue: PsiElement?,
        private val typeTextValue: String
    ) {
        fun name(): String = nameValue
        fun kind(): MondSymbol.Kind = kindValue
        fun declaration(): PsiElement? = declarationValue
        fun typeText(): String = typeTextValue

        override fun equals(other: Any?): Boolean {
            if (this === other) return true
            if (other !is Member) return false
            return nameValue == other.nameValue
                    && kindValue == other.kindValue
                    && declarationValue == other.declarationValue
                    && typeTextValue == other.typeTextValue
        }

        override fun hashCode(): Int {
            var result = nameValue.hashCode()
            result = 31 * result + kindValue.hashCode()
            result = 31 * result + (declarationValue?.hashCode() ?: 0)
            result = 31 * result + typeTextValue.hashCode()
            return result
        }

        override fun toString(): String =
            "Member[name=$nameValue, kind=$kindValue, declaration=$declarationValue, typeText=$typeTextValue]"
    }

    /** Members that are properties rather than functions, see the library docs. */
    private val CONSTANT_MEMBERS = setOf("PI", "E", "length")

    /** Members of the expression the caret follows, i.e. of `obj` in `obj.<caret>`. */
    @JvmStatic
    fun members(position: PsiElement): List<Member> {
        val members = LinkedHashMap<String, Member>()
        val qualifier = MondCompletionContext.qualifierText(position)
        collectModuleAndNamespace(members, position, qualifier)

        val shape = MondObjectShape.of(MondCompletionContext.qualifierLeaf(position))
        for (entry in shape.declarations()) {
            members.putIfAbsent(entry.key, Member(entry.key, MondSymbol.Kind.VAR, entry.value, MondI18n.message("completion.field")))
        }
        for (member in MondLibrarySymbols.allMembers(shape.kind())) {
            members.putIfAbsent(member, valueMember(member))
        }
        return members.values.toList()
    }

    private fun collectModuleAndNamespace(
        members: MutableMap<String, Member>,
        position: PsiElement,
        qualifier: String?
    ) {
        if (qualifier == null) return
        for (symbol in MondScopeResolver.resolve(position, qualifier)) {
            val target = symbol.target()
            if (symbol.kind() != MondSymbol.Kind.MODULE || target !is PsiFile) continue
            for (exported in MondModuleIndex.exportedSymbols(target)) {
                members.putIfAbsent(
                    exported.name(),
                    Member(
                        exported.name(),
                        exported.kind(),
                        exported.navigationElement(),
                        MondI18n.message("completion.export")
                    )
                )
            }
        }
        if (!MondLibrarySymbols.isNamespace(qualifier)) return
        for (member in MondLibrarySymbols.namespaceMembers(qualifier)) {
            members.putIfAbsent(member, valueMember(member))
        }
    }

    private fun valueMember(name: String): Member {
        val kind = if (CONSTANT_MEMBERS.contains(name)) MondSymbol.Kind.CONST else MondSymbol.Kind.FUNCTION
        return Member(name, kind, null, MondI18n.message("completion.member"))
    }
}
