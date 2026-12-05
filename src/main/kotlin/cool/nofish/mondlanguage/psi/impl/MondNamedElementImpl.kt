package cool.nofish.mondlanguage.psi.impl

import com.intellij.extapi.psi.ASTWrapperPsiElement
import com.intellij.lang.ASTNode
import com.intellij.psi.PsiElement
import cool.nofish.mondlanguage.psi.MondNamedElement
import org.jetbrains.annotations.NotNull
import org.jetbrains.annotations.Nullable

open class MondNamedElementImpl(@NotNull node: ASTNode) : ASTWrapperPsiElement(node), MondNamedElement {

    @Nullable
    override fun getNameIdentifier(): PsiElement? = MondPsiImplUtil.findIdentifier(this)

    @Nullable
    override fun getName(): String? {
        val identifier = getNameIdentifier()
        return identifier?.getText()
    }

    @NotNull
    override fun setName(@NotNull newName: String): PsiElement = MondPsiImplUtil.rename(this, newName)
}
