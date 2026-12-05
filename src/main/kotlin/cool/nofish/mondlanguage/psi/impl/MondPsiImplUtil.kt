package cool.nofish.mondlanguage.psi.impl

import com.intellij.lang.ASTNode
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiNameIdentifierOwner
import com.intellij.psi.TokenType
import cool.nofish.mondlanguage.MondElementFactory
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull
import org.jetbrains.annotations.Nullable

object MondPsiImplUtil {

    @JvmStatic
    @Nullable
    fun findIdentifier(@NotNull element: PsiElement): PsiElement? {
        val elementType = element.getNode().getElementType()
        if (elementType === MondTypes.UDO_DECLARATION) {
            val operator: ASTNode? = element.getNode().findChildByType(MondTypes.UDO_OP)
            return operator?.getPsi()
        }
        val node: ASTNode? = element.getNode().findChildByType(MondTypes.IDENTIFIER)
        return node?.getPsi()
    }

    @JvmStatic
    @NotNull
    fun rename(@NotNull element: PsiNameIdentifierOwner, @NotNull newName: String): PsiElement {
        val identifier = element.getNameIdentifier()
        if (identifier != null && identifier.getNode().getElementType() === MondTypes.UDO_OP) return element
        val replacement = MondElementFactory.createIdentifier(element.getProject(), newName)
        if (identifier != null && replacement != null) {
            identifier.replace(replacement)
        }
        return element
    }

    @JvmStatic
    @Nullable
    fun findInitializer(@NotNull element: PsiElement): PsiElement? {
        var next: ASTNode? = element.getNode().findChildByType(MondTypes.ASSIGN) ?: return null
        next = next?.getTreeNext()
        while (next != null && next.getElementType() === TokenType.WHITE_SPACE) {
            next = next?.getTreeNext()
        }
        return next?.getPsi()
    }
}
