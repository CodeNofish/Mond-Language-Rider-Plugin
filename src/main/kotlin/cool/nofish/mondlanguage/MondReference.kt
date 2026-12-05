package cool.nofish.mondlanguage

import com.intellij.codeInsight.lookup.LookupElementBuilder
import com.intellij.openapi.util.TextRange
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiElementResolveResult
import com.intellij.psi.PsiPolyVariantReferenceBase
import com.intellij.psi.ResolveResult
import cool.nofish.mondlanguage.completion.MondMemberResolver
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull

class MondReference : PsiPolyVariantReferenceBase<PsiElement> {
    enum class Kind { SYMBOL, MODULE, QUALIFIED, REQUIRE }

    private val name: String
    private val kind: Kind

    constructor(element: PsiElement, range: TextRange, @NotNull name: String, @NotNull kind: Kind) : super(
        element,
        range
    ) {
        this.name = name
        this.kind = kind
    }

    companion object {
        @JvmStatic
        @NotNull
        fun symbol(@NotNull element: PsiElement, @NotNull name: String): MondReference =
            MondReference(element, TextRange.from(0, element.textLength), name, Kind.SYMBOL)

        @JvmStatic
        @NotNull
        fun module(@NotNull element: PsiElement, @NotNull name: String): MondReference =
            MondReference(element, textRange(element), name, Kind.MODULE)

        @JvmStatic
        @NotNull
        fun require(@NotNull element: PsiElement, @NotNull name: String): MondReference =
            MondReference(element, textRange(element), name, Kind.REQUIRE)

        @JvmStatic
        @NotNull
        fun qualified(@NotNull element: PsiElement, @NotNull name: String): MondReference =
            MondReference(element, TextRange.from(0, element.textLength), name, Kind.QUALIFIED)

        private fun textRange(element: PsiElement): TextRange {
            val length = element.textLength
            return if (element.node?.elementType == MondTypes.STRING && length >= 2) {
                TextRange.create(1, length - 1)
            } else {
                TextRange.from(0, length)
            }
        }
    }

    override fun multiResolve(incompleteCode: Boolean): Array<ResolveResult> {
        val targets = when (kind) {
            Kind.MODULE, Kind.REQUIRE -> resolveModules()
            Kind.QUALIFIED -> resolveQualified()
            else -> resolveSymbols()
        }
        val results = ArrayList<ResolveResult>(targets.size)
        for (target in targets) results.add(PsiElementResolveResult(target))
        return results.toTypedArray()
    }

    override fun getVariants(): Array<Any> {
        if (kind == Kind.MODULE || kind == Kind.REQUIRE) {
            val names = LinkedHashSet<String>()
            for (file in MondModuleIndex.listModules(element)) {
                names.add(MondModuleIndex.baseName(file))
            }
            return names.map { name ->
                LookupElementBuilder.create(name)
                    .withIcon(MondIcons.FILE)
                    .withTypeText("module", true) as Any
            }.toTypedArray()
        }
        if (kind == Kind.QUALIFIED) {
            return MondMemberResolver.members(element).map { member ->
                LookupElementBuilder.create(member.name())
                    .withIcon(if (member.kind() == MondSymbol.Kind.CONST) MondIcons.CONSTANT else MondIcons.FUNCTION)
                    .withTypeText(member.typeText(), true) as Any
            }.toTypedArray()
        }
        val names = LinkedHashSet<String>()
        for (symbol in MondScopeResolver.visibleSymbols(element)) {
            names.add(symbol.name())
        }
        return names.map { name ->
            LookupElementBuilder.create(name)
                .withIcon(MondIcons.VARIABLE)
                .withTypeText("symbol", true) as Any
        }.toTypedArray()
    }

    override fun handleElementRename(@NotNull newElementName: String): PsiElement {
        val target = element
        val replacement = if (target.node?.elementType == MondTypes.STRING) {
            MondElementFactory.createString(target.project, newElementName)
        } else {
            MondElementFactory.createIdentifier(target.project, newElementName)
        }
        if (replacement != null) target.replace(replacement)
        return target
    }

    private fun resolveModules(): List<PsiElement> = ArrayList(MondModuleIndex.resolveModule(element, name))

    private fun resolveSymbols(): List<PsiElement> {
        val result = ArrayList<PsiElement>()
        for (symbol in MondScopeResolver.resolve(element, name)) {
            val target = symbol.navigationElement()
            if (target != null && symbol.kind() != MondSymbol.Kind.BUILTIN) result.add(target)
        }
        return result
    }

    private fun resolveQualified(): List<PsiElement> {
        val result = ArrayList<PsiElement>()
        for (member in MondMemberResolver.members(element)) {
            val declaration = member.declaration()
            if (name != member.name() || declaration == null) continue
            result.add(declaration)
        }
        return result
    }
}
