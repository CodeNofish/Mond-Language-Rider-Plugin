package cool.nofish.mondlanguage;

import com.intellij.ide.structureView.StructureViewModel;
import com.intellij.ide.structureView.StructureViewModelBase;
import com.intellij.ide.structureView.StructureViewTreeElement;
import com.intellij.ide.util.treeView.smartTree.Sorter;
import com.intellij.openapi.editor.Editor;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

public class MondStructureViewModel extends StructureViewModelBase implements StructureViewModel.ElementInfoProvider {
    public MondStructureViewModel(@NotNull PsiFile psiFile, @Nullable Editor editor) {
        super(psiFile, editor, new MondStructureViewElement(psiFile));
        withSorters(Sorter.ALPHA_SORTER);
        withSuitableClasses(PsiElement.class);
    }

    @Override
    public boolean isAlwaysShowsPlus(StructureViewTreeElement element) {
        return false;
    }

    @Override
    public boolean isAlwaysLeaf(StructureViewTreeElement element) {
        Object value = element.getValue();
        return !(value instanceof PsiFile) && !(value instanceof PsiElement psiElement && MondUtil.isDeclaration(psiElement));
    }

    @Override
    public boolean shouldEnterElement(Object element) {
        return element instanceof PsiElement psiElement && MondUtil.isDeclaration(psiElement);
    }
}
