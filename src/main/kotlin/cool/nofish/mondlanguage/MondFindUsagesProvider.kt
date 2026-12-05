package cool.nofish.mondlanguage

import com.intellij.lang.cacheBuilder.DefaultWordsScanner
import com.intellij.lang.cacheBuilder.WordsScanner
import com.intellij.lang.findUsages.FindUsagesProvider
import com.intellij.psi.PsiElement
import cool.nofish.mondlanguage.psi.MondTypes

class MondFindUsagesProvider : FindUsagesProvider {
    override fun getWordsScanner(): WordsScanner? =
        DefaultWordsScanner(
            MondLexerAdapter(),
            MondTokenSets.IDENTIFIERS,
            MondTokenSets.COMMENTS,
            MondTokenSets.STRINGS
        )

    override fun canFindUsagesFor(psiElement: PsiElement): Boolean = MondUtil.isDeclaration(psiElement)

    override fun getHelpId(psiElement: PsiElement): String? = null

    override fun getType(element: PsiElement): String {
        val type = element.getNode().getElementType()
        if (type == MondTypes.FUNCTION_DECLARATION) return "function"
        if (type == MondTypes.SEQ_DECLARATION) return "sequence"
        if (type == MondTypes.CONST_BINDING) return "constant"
        if (type == MondTypes.PARAMETER) return "parameter"
        if (type == MondTypes.NAMED_BINDING) return "variable"
        if (type == MondTypes.UDO_DECLARATION) return "operator"
        return "variable"
    }

    override fun getDescriptiveName(element: PsiElement): String {
        val name = MondUtil.nameOf(element)
        return name ?: "<anonymous>"
    }

    override fun getNodeText(element: PsiElement, useFullName: Boolean): String = getDescriptiveName(element)
}
