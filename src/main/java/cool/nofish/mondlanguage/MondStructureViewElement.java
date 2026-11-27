package cool.nofish.mondlanguage;

import com.intellij.ide.util.treeView.smartTree.SortableTreeElement;
import com.intellij.ide.util.treeView.smartTree.TreeElement;
import com.intellij.navigation.ItemPresentation;
import com.intellij.ide.structureView.StructureViewTreeElement;
import com.intellij.psi.NavigatablePsiElement;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import javax.swing.Icon;
import java.util.ArrayList;
import java.util.List;

public class MondStructureViewElement implements StructureViewTreeElement, SortableTreeElement {
    private final PsiElement element;

    public MondStructureViewElement(@NotNull PsiElement element) {
        this.element = element;
    }

    @Override
    public Object getValue() {
        return element;
    }

    @Override
    public void navigate(boolean requestFocus) {
        if (element instanceof NavigatablePsiElement navigatable) navigatable.navigate(requestFocus);
    }

    @Override
    public boolean canNavigate() {
        return element instanceof NavigatablePsiElement navigatable && navigatable.canNavigate();
    }

    @Override
    public boolean canNavigateToSource() {
        return element instanceof NavigatablePsiElement navigatable && navigatable.canNavigateToSource();
    }

    @NotNull
    @Override
    public String getAlphaSortKey() {
        String name = MondUtil.nameOf(element);
        return name == null ? "" : name;
    }

    @NotNull
    @Override
    public ItemPresentation getPresentation() {
        return new ItemPresentation() {
            @Nullable
            @Override
            public String getPresentableText() {
                if (element instanceof PsiFile file) return file.getName();
                String name = MondUtil.nameOf(element);
                return name == null ? element.getText() : name;
            }

            @Nullable
            @Override
            public String getLocationString() {
                PsiFile file = element.getContainingFile();
                return file == null ? null : file.getName();
            }

            @Nullable
            @Override
            public Icon getIcon(boolean unused) {
                return MondIcons.iconForDeclaration(element);
            }
        };
    }

    @Override
    public TreeElement @NotNull [] getChildren() {
        List<TreeElement> children = new ArrayList<>();
        if (element instanceof PsiFile file) {
            for (PsiElement declaration : MondUtil.declarationsInFile(file)) {
                if (MondUtil.isTopLevelDeclaration(declaration)) {
                    children.add(new MondStructureViewElement(declaration));
                }
            }
        }
        return children.toArray(TreeElement.EMPTY_ARRAY);
    }
}
