package cool.nofish.mondlanguage

import com.intellij.patterns.PlatformPatterns
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiReference
import com.intellij.psi.PsiReferenceContributor
import com.intellij.psi.PsiReferenceProvider
import com.intellij.psi.PsiReferenceRegistrar
import com.intellij.util.ProcessingContext
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull

class MondReferenceContributor : PsiReferenceContributor() {
    override fun registerReferenceProviders(@NotNull registrar: PsiReferenceRegistrar) {
        registrar.registerReferenceProvider(PlatformPatterns.psiElement(), object : PsiReferenceProvider() {
            override fun getReferencesByElement(
                @NotNull element: PsiElement,
                @NotNull context: ProcessingContext
            ): Array<PsiReference> {
                val type = element.node?.elementType
                if (type == MondTypes.IDENTIFIER) return identifierReferences(element)
                if (type == MondTypes.STRING) return stringReferences(element)
                return PsiReference.EMPTY_ARRAY
            }
        })
    }

    companion object {
        private fun identifierReferences(element: PsiElement): Array<PsiReference> {
            if (MondUtil.isDeclarationName(element) || MondUtil.isImportSourceName(element)) {
                return PsiReference.EMPTY_ARRAY
            }
            if (MondUtil.isModuleName(element)) {
                return arrayOf(MondReference.module(element, MondModuleIndex.moduleName(element)))
            }
            if (MondUtil.isMemberAccess(element)) {
                return arrayOf(MondReference.qualified(element, element.text))
            }
            return arrayOf(MondReference.symbol(element, element.text))
        }

        private fun stringReferences(element: PsiElement): Array<PsiReference> {
            val name = MondModuleIndex.normalizeModuleName(element.text)
            val parent = element.parent
            if (parent != null && parent.node?.elementType == MondTypes.MODULE_REFERENCE) {
                return arrayOf(MondReference.module(element, name))
            }
            if (MondUtil.isRequireArgument(element)) {
                return arrayOf(MondReference.require(element, name))
            }
            return PsiReference.EMPTY_ARRAY
        }
    }
}
