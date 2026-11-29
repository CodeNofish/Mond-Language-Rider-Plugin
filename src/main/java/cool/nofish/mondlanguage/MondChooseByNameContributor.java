package cool.nofish.mondlanguage;

import com.intellij.navigation.ChooseByNameContributorEx;
import com.intellij.navigation.NavigationItem;
import com.intellij.openapi.project.Project;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiManager;
import com.intellij.psi.search.FileTypeIndex;
import com.intellij.psi.search.GlobalSearchScope;
import com.intellij.util.Processor;
import com.intellij.util.indexing.FindSymbolParameters;
import com.intellij.util.indexing.IdFilter;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.Collection;

public class MondChooseByNameContributor implements ChooseByNameContributorEx {
    @Override
    public void processNames(@NotNull Processor<? super String> processor,
                             @NotNull GlobalSearchScope scope,
                             @Nullable IdFilter filter) {
        Project project = scope.getProject();
        if (project == null) return;
        for (var virtualFile : FileTypeIndex.getFiles(MondFileType.INSTANCE, scope)) {
            PsiFile file = PsiManager.getInstance(project).findFile(virtualFile);
            if (file == null) continue;
            for (PsiElement declaration : MondUtil.declarationsInFile(file)) {
                String name = MondUtil.nameOf(declaration);
                if (name != null && !processor.process(name)) return;
            }
        }
    }

    @Override
    public void processElementsWithName(@NotNull String name,
                                        @NotNull Processor<? super NavigationItem> processor,
                                        @NotNull FindSymbolParameters parameters) {
        Project project = parameters.getProject();
        Collection<com.intellij.openapi.vfs.VirtualFile> files =
                FileTypeIndex.getFiles(MondFileType.INSTANCE, parameters.getSearchScope());
        for (var virtualFile : files) {
            PsiFile file = PsiManager.getInstance(project).findFile(virtualFile);
            if (file == null) continue;
            for (PsiElement declaration : MondUtil.declarationsInFile(file)) {
                if (name.equals(MondUtil.nameOf(declaration)) && declaration instanceof NavigationItem item) {
                    if (!processor.process(item)) return;
                }
            }
        }
    }
}
