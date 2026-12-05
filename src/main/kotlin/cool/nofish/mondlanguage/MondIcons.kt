package cool.nofish.mondlanguage

import com.intellij.icons.AllIcons
import com.intellij.openapi.util.IconLoader
import com.intellij.psi.PsiElement
import cool.nofish.mondlanguage.psi.MondTypes
import javax.swing.Icon

class MondIcons private constructor() {
    companion object {
        @JvmField
        val FILE: Icon = IconLoader.getIcon("/icons/mond.svg", MondIcons::class.java)

        @JvmField
        val FUNCTION: Icon = AllIcons.Nodes.Function

        @JvmField
        val VARIABLE: Icon = AllIcons.Nodes.Variable

        @JvmField
        val CONSTANT: Icon = AllIcons.Nodes.Constant

        @JvmStatic
        fun iconForDeclaration(element: PsiElement): Icon {
            val node = element.getNode() ?: return FILE
            val type = node.getElementType()
            if (type == MondTypes.FUNCTION_DECLARATION || type == MondTypes.UDO_DECLARATION) return FUNCTION
            if (type == MondTypes.CONST_BINDING) return CONSTANT
            if (type == MondTypes.VAR_BINDING || type == MondTypes.PARAMETER) return VARIABLE
            return FILE
        }
    }
}
