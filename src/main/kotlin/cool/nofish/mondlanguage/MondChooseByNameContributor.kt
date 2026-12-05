package cool.nofish.mondlanguage

import com.intellij.navigation.ChooseByNameContributorEx
import com.intellij.navigation.NavigationItem
import com.intellij.openapi.project.Project
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiManager
import com.intellij.psi.search.FileTypeIndex
import com.intellij.psi.search.GlobalSearchScope
import com.intellij.util.Processor
import com.intellij.util.indexing.FindSymbolParameters
import com.intellij.util.indexing.IdFilter

class MondChooseByNameContributor : ChooseByNameContributorEx {
    override fun processNames(processor: Processor<in String>, scope: GlobalSearchScope, filter: IdFilter?) {
        val project: Project = scope.getProject() ?: return
        for (virtualFile in FileTypeIndex.getFiles(MondFileType.INSTANCE, scope)) {
            val file: PsiFile = PsiManager.getInstance(project).findFile(virtualFile) ?: continue
            for (declaration: PsiElement in MondUtil.declarationsInFile(file)) {
                val name = MondUtil.nameOf(declaration)
                if (name != null && !processor.process(name)) return
            }
        }
    }

    override fun processElementsWithName(
        name: String,
        processor: Processor<in NavigationItem>,
        parameters: FindSymbolParameters
    ) {
        val project: Project = parameters.getProject()
        val files = FileTypeIndex.getFiles(MondFileType.INSTANCE, parameters.getSearchScope())
        for (virtualFile in files) {
            val file: PsiFile = PsiManager.getInstance(project).findFile(virtualFile) ?: continue
            for (declaration: PsiElement in MondUtil.declarationsInFile(file)) {
                if (name == MondUtil.nameOf(declaration) && declaration is NavigationItem) {
                    if (!processor.process(declaration)) return
                }
            }
        }
    }
}
