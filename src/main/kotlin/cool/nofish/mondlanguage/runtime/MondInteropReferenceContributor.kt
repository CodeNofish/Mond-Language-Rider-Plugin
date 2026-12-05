package cool.nofish.mondlanguage.runtime

import com.intellij.codeInsight.lookup.LookupElementBuilder
import com.intellij.openapi.project.Project
import com.intellij.openapi.vfs.VirtualFile
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiElementResolveResult
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiManager
import com.intellij.psi.PsiReference
import com.intellij.psi.PsiReferenceBase
import com.intellij.psi.PsiReferenceContributor
import com.intellij.psi.PsiReferenceProvider
import com.intellij.psi.PsiReferenceRegistrar
import com.intellij.psi.search.FileTypeIndex
import com.intellij.psi.search.GlobalSearchScope
import com.intellij.psi.util.PsiTreeUtil
import com.intellij.patterns.PlatformPatterns
import com.intellij.util.ProcessingContext
import cool.nofish.mondlanguage.MondFileType
import cool.nofish.mondlanguage.MondIcons
import cool.nofish.mondlanguage.MondUtil
import cool.nofish.mondlanguage.psi.MondFunctionDeclaration
import cool.nofish.mondlanguage.psi.MondSeqDeclaration
import cool.nofish.mondlanguage.psi.MondUdoDeclaration

/** Resolves `state["name"]` and `MondFunction("name")` host bindings to Mond declarations. */
class MondInteropReferenceContributor : PsiReferenceContributor() {
    override fun registerReferenceProviders(registrar: PsiReferenceRegistrar) {
        registrar.registerReferenceProvider(PlatformPatterns.psiElement(), object : PsiReferenceProvider() {
            override fun getReferencesByElement(element: PsiElement, context: ProcessingContext): Array<PsiReference> {
                val literal = interopLiteral(element) ?: return emptyArray()
                return arrayOf(MondInteropReference(literal, literal.text.substring(1, literal.text.length - 1)))
            }
        })
    }

    companion object {
        private fun interopLiteral(element: PsiElement): PsiElement? {
            var current: PsiElement? = element
            repeat(5) {
                val candidate = current ?: return null
                val text = candidate.text
                if (text.length >= 3) {
                    val first = text[0]
                    val last = text[text.length - 1]
                    if ((first == '"' || first == '\'') && last == first && text.substring(1, text.length - 1).isNotBlank()) {
                        val previous = PsiTreeUtil.prevVisibleLeaf(candidate)
                        val before = previous?.let { PsiTreeUtil.prevVisibleLeaf(it) }
                        if (before?.text == "state" && previous?.text == "[") return candidate
                        if (before?.text == "MondFunction" && previous?.text == "(") return candidate
                    }
                }
                current = candidate.parent
            }
            return null
        }
    }
}

class MondInteropReference(element: PsiElement, private val name: String) :
    PsiReferenceBase<PsiElement>(element, com.intellij.openapi.util.TextRange(1, element.textLength - 1)) {

    override fun resolve(): PsiElement? = declarations(element.project, name).firstOrNull()

    override fun getVariants(): Array<Any> =
        declarations(element.project, null)
            .mapNotNull { MondUtil.nameOf(it) }
            .map { LookupElementBuilder.create(it).withIcon(MondIcons.FUNCTION) as Any }
            .toTypedArray()

    override fun handleElementRename(newElementName: String): PsiElement = element

    companion object {
        private fun declarations(project: Project, name: String?): List<PsiElement> {
            val result = mutableListOf<PsiElement>()
            val files = FileTypeIndex.getFiles(MondFileType.INSTANCE, GlobalSearchScope.allScope(project))
            val manager = PsiManager.getInstance(project)
            for (file in files) {
                collect(manager, file, name, result)
            }
            return result
        }

        private fun collect(manager: PsiManager, file: VirtualFile, name: String?, result: MutableList<PsiElement>) {
            val psi: PsiFile = manager.findFile(file) ?: return
            val candidates = mutableListOf<PsiElement>()
            candidates.addAll(PsiTreeUtil.findChildrenOfType(psi, MondFunctionDeclaration::class.java))
            candidates.addAll(PsiTreeUtil.findChildrenOfType(psi, MondSeqDeclaration::class.java))
            candidates.addAll(PsiTreeUtil.findChildrenOfType(psi, MondUdoDeclaration::class.java))
            for (candidate in candidates) {
                val declared = MondUtil.nameOf(candidate) ?: continue
                if (name == null || declared == name) result.add(candidate)
            }
        }
    }
}
