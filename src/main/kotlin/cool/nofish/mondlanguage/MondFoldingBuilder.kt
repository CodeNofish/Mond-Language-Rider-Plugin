package cool.nofish.mondlanguage

import com.intellij.lang.ASTNode
import com.intellij.lang.folding.FoldingBuilderEx
import com.intellij.lang.folding.FoldingDescriptor
import com.intellij.openapi.editor.Document
import com.intellij.openapi.project.DumbAware
import com.intellij.openapi.util.TextRange
import com.intellij.psi.PsiElement
import com.intellij.psi.tree.IElementType
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.psi.MondTypes

class MondFoldingBuilder : FoldingBuilderEx(), DumbAware {
    companion object {
        private val FOLDABLE: Set<IElementType> = setOf(
            MondTypes.BLOCK,
            MondTypes.CASE_CLAUSE,
            MondTypes.ARRAY_INITIALIZER,
            MondTypes.OBJECT_INITIALIZER,
            MondTypes.PARAMETER_LIST
        )
    }

    override fun buildFoldRegions(
        root: PsiElement,
        document: Document,
        quick: Boolean
    ): Array<FoldingDescriptor> {
        val descriptors = ArrayList<FoldingDescriptor>()
        for (element: PsiElement in PsiTreeUtil.findChildrenOfType(root, PsiElement::class.java)) {
            val type = element.getNode().getElementType()
            val range: TextRange = element.getTextRange()
            if (FOLDABLE.contains(type) && range.getLength() > 2 &&
                document.getLineNumber(range.getStartOffset()) != document.getLineNumber(range.getEndOffset())
            ) {
                descriptors.add(FoldingDescriptor(element.getNode(), range))
            } else if (type == MondTypes.BLOCK_COMMENT && range.getLength() > 4 &&
                document.getLineNumber(range.getStartOffset()) != document.getLineNumber(range.getEndOffset())
            ) {
                descriptors.add(FoldingDescriptor(element.getNode(), range))
            }
        }
        return descriptors.toTypedArray()
    }

    override fun getPlaceholderText(node: ASTNode): String? {
        val type = node.getElementType()
        if (type == MondTypes.BLOCK_COMMENT) return "/* ... */"
        if (type == MondTypes.ARRAY_INITIALIZER) return "[...]"
        if (type == MondTypes.OBJECT_INITIALIZER) return "{...}"
        if (type == MondTypes.PARAMETER_LIST) return "(...)"
        return "{...}"
    }

    override fun isCollapsedByDefault(node: ASTNode): Boolean = false
}
