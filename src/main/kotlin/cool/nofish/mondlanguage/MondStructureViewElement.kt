package cool.nofish.mondlanguage

import com.intellij.ide.structureView.StructureViewTreeElement
import com.intellij.ide.util.treeView.smartTree.SortableTreeElement
import com.intellij.ide.util.treeView.smartTree.TreeElement
import com.intellij.navigation.ItemPresentation
import com.intellij.psi.NavigatablePsiElement
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import javax.swing.Icon

class MondStructureViewElement(private val element: PsiElement) : StructureViewTreeElement, SortableTreeElement {
    override fun getValue(): Any = element

    override fun navigate(requestFocus: Boolean) {
        if (element is NavigatablePsiElement) element.navigate(requestFocus)
    }

    override fun canNavigate(): Boolean = element is NavigatablePsiElement && element.canNavigate()

    override fun canNavigateToSource(): Boolean = element is NavigatablePsiElement && element.canNavigateToSource()

    override fun getAlphaSortKey(): String {
        val name = MondUtil.nameOf(element)
        return name ?: ""
    }

    override fun getPresentation(): ItemPresentation = object : ItemPresentation {
        override fun getPresentableText(): String? {
            val file = element as? PsiFile
            if (file != null) return file.getName()
            val name = MondUtil.nameOf(element)
            return name ?: element.getText()
        }

        override fun getLocationString(): String? {
            val file: PsiFile? = element.getContainingFile()
            return file?.getName()
        }

        override fun getIcon(unused: Boolean): Icon? = MondIcons.iconForDeclaration(element)
    }

    override fun getChildren(): Array<TreeElement> {
        val children = ArrayList<TreeElement>()
        val file = element as? PsiFile
        if (file != null) {
            for (declaration: PsiElement in MondUtil.declarationsInFile(file)) {
                if (MondUtil.isTopLevelDeclaration(declaration)) {
                    children.add(MondStructureViewElement(declaration))
                }
            }
        }
        return children.toTypedArray()
    }
}
