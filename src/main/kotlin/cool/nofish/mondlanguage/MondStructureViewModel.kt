package cool.nofish.mondlanguage

import com.intellij.ide.structureView.StructureViewModel
import com.intellij.ide.structureView.StructureViewModelBase
import com.intellij.ide.structureView.StructureViewTreeElement
import com.intellij.ide.util.treeView.smartTree.Sorter
import com.intellij.openapi.editor.Editor
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile

class MondStructureViewModel(psiFile: PsiFile, editor: Editor?) :
    StructureViewModelBase(psiFile, editor, MondStructureViewElement(psiFile)),
    StructureViewModel.ElementInfoProvider {
    init {
        withSorters(Sorter.ALPHA_SORTER)
        withSuitableClasses(PsiElement::class.java)
    }

    override fun isAlwaysShowsPlus(element: StructureViewTreeElement): Boolean = false

    override fun isAlwaysLeaf(element: StructureViewTreeElement): Boolean {
        val value = element.getValue()
        return value !is PsiFile && !(value is PsiElement && MondUtil.isDeclaration(value))
    }

    override fun shouldEnterElement(element: Any): Boolean =
        element is PsiElement && MondUtil.isDeclaration(element)
}
