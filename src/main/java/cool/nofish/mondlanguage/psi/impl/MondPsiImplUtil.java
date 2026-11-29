package cool.nofish.mondlanguage.psi.impl;

import com.intellij.lang.ASTNode;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiNameIdentifierOwner;
import cool.nofish.mondlanguage.MondElementFactory;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

public final class MondPsiImplUtil {
    private MondPsiImplUtil() {
    }

    @Nullable
    public static PsiElement findIdentifier(@NotNull PsiElement element) {
        var elementType = element.getNode().getElementType();
        if (elementType == MondTypes.UDO_DECLARATION) {
            ASTNode operator = element.getNode().findChildByType(MondTypes.UDO_OP);
            return operator == null ? null : operator.getPsi();
        }
        ASTNode node = element.getNode().findChildByType(MondTypes.IDENTIFIER);
        return node == null ? null : node.getPsi();
    }

    @NotNull
    public static PsiElement rename(@NotNull PsiNameIdentifierOwner element, @NotNull String newName) {
        PsiElement identifier = element.getNameIdentifier();
        if (identifier != null && identifier.getNode().getElementType() == MondTypes.UDO_OP) return element;
        PsiElement replacement = MondElementFactory.createIdentifier(element.getProject(), newName);
        if (identifier != null && replacement != null) {
            identifier.replace(replacement);
        }
        return element;
    }

    @Nullable
    public static PsiElement findInitializer(@NotNull PsiElement element) {
        ASTNode assign = element.getNode().findChildByType(MondTypes.ASSIGN);
        if (assign == null) return null;
        ASTNode next = assign.getTreeNext();
        while (next != null && next.getElementType() == com.intellij.psi.TokenType.WHITE_SPACE) {
            next = next.getTreeNext();
        }
        return next == null ? null : next.getPsi();
    }
}
