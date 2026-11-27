package cool.nofish.mondlanguage;

import com.intellij.icons.AllIcons;
import com.intellij.openapi.util.IconLoader;
import org.jetbrains.annotations.NotNull;

import javax.swing.Icon;

public final class MondIcons {
    public static final Icon FILE = IconLoader.getIcon("/icons/mond.svg", MondIcons.class);
    public static final Icon FUNCTION = AllIcons.Nodes.Function;
    public static final Icon VARIABLE = AllIcons.Nodes.Variable;
    public static final Icon CONSTANT = AllIcons.Nodes.Constant;

    private MondIcons() {
    }

    @NotNull
    public static Icon iconForDeclaration(@NotNull com.intellij.psi.PsiElement element) {
        com.intellij.lang.ASTNode node = element.getNode();
        if (node == null) return FILE;
        com.intellij.psi.tree.IElementType type = node.getElementType();
        if (type == cool.nofish.mondlanguage.psi.MondTypes.FUNCTION_DECLARATION
                || type == cool.nofish.mondlanguage.psi.MondTypes.UDO_DECLARATION) return FUNCTION;
        if (type == cool.nofish.mondlanguage.psi.MondTypes.CONST_BINDING) return CONSTANT;
        if (type == cool.nofish.mondlanguage.psi.MondTypes.VAR_BINDING
                || type == cool.nofish.mondlanguage.psi.MondTypes.PARAMETER) return VARIABLE;
        return FILE;
    }
}
