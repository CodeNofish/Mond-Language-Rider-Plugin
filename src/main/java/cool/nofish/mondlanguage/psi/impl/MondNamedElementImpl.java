package cool.nofish.mondlanguage.psi.impl;

import com.intellij.extapi.psi.ASTWrapperPsiElement;
import com.intellij.lang.ASTNode;
import com.intellij.psi.PsiElement;
import cool.nofish.mondlanguage.psi.MondNamedElement;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

public abstract class MondNamedElementImpl extends ASTWrapperPsiElement implements MondNamedElement {
    public MondNamedElementImpl(@NotNull ASTNode node) {
        super(node);
    }

    @Nullable
    @Override
    public PsiElement getNameIdentifier() {
        return MondPsiImplUtil.findIdentifier(this);
    }

    @Nullable
    @Override
    public String getName() {
        PsiElement identifier = getNameIdentifier();
        return identifier == null ? null : identifier.getText();
    }

    @NotNull
    @Override
    public PsiElement setName(@NotNull String newName) {
        return MondPsiImplUtil.rename(this, newName);
    }
}
