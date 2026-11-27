package cool.nofish.mondlanguage;

import com.intellij.lang.ASTNode;
import com.intellij.lang.folding.FoldingBuilderEx;
import com.intellij.lang.folding.FoldingDescriptor;
import com.intellij.openapi.editor.Document;
import com.intellij.openapi.project.DumbAware;
import com.intellij.openapi.util.TextRange;
import com.intellij.psi.PsiElement;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.List;
import java.util.Set;

public class MondFoldingBuilder extends FoldingBuilderEx implements DumbAware {
    private static final Set<IElementType> FOLDABLE = Set.of(
            MondTypes.BLOCK,
            MondTypes.CASE_CLAUSE,
            MondTypes.ARRAY_INITIALIZER,
            MondTypes.OBJECT_INITIALIZER,
            MondTypes.PARAMETER_LIST
    );

    @NotNull
    @Override
    public FoldingDescriptor @NotNull [] buildFoldRegions(@NotNull PsiElement root,
                                                          @NotNull Document document,
                                                          boolean quick) {
        List<FoldingDescriptor> descriptors = new ArrayList<>();
        for (PsiElement element : PsiTreeUtil.findChildrenOfType(root, PsiElement.class)) {
            IElementType type = element.getNode().getElementType();
            TextRange range = element.getTextRange();
            if (FOLDABLE.contains(type) && range.getLength() > 2
                    && document.getLineNumber(range.getStartOffset()) != document.getLineNumber(range.getEndOffset())) {
                descriptors.add(new FoldingDescriptor(element.getNode(), range));
            } else if (type == MondTypes.BLOCK_COMMENT && range.getLength() > 4
                    && document.getLineNumber(range.getStartOffset()) != document.getLineNumber(range.getEndOffset())) {
                descriptors.add(new FoldingDescriptor(element.getNode(), range));
            }
        }
        return descriptors.toArray(FoldingDescriptor.EMPTY_ARRAY);
    }

    @Nullable
    @Override
    public String getPlaceholderText(@NotNull ASTNode node) {
        IElementType type = node.getElementType();
        if (type == MondTypes.BLOCK_COMMENT) return "/* ... */";
        if (type == MondTypes.ARRAY_INITIALIZER) return "[...]";
        if (type == MondTypes.OBJECT_INITIALIZER) return "{...}";
        if (type == MondTypes.PARAMETER_LIST) return "(...)";
        return "{...}";
    }

    @Override
    public boolean isCollapsedByDefault(@NotNull ASTNode node) {
        return false;
    }
}
