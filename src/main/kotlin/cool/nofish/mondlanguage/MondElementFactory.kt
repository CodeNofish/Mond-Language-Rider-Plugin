package cool.nofish.mondlanguage

import com.intellij.lang.ASTNode
import com.intellij.openapi.project.Project
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiFileFactory
import com.intellij.psi.tree.IElementType
import cool.nofish.mondlanguage.psi.MondTypes

object MondElementFactory {
    @JvmStatic
    fun createFile(project: Project, text: String): PsiFile =
        PsiFileFactory.getInstance(project).createFileFromText("dummy.mnd", MondFileType.INSTANCE, text)

    @JvmStatic
    fun createIdentifier(project: Project, name: String): PsiElement? =
        findNode(createFile(project, "var " + name + " = 0;").getNode(), MondTypes.IDENTIFIER)

    @JvmStatic
    fun createString(project: Project, value: String): PsiElement? =
        findNode(createFile(project, "var s = \"" + value.replace("\"", "\\\"") + "\";").getNode(), MondTypes.STRING)

    private fun findNode(node: ASTNode, type: IElementType): PsiElement? {
        if (node.getElementType() == type) return node.getPsi()
        for (child: ASTNode in node.getChildren(null)) {
            val found = findNode(child, type)
            if (found != null) return found
        }
        return null
    }
}
