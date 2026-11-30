package cool.nofish.mondlanguage.completion;

import com.intellij.openapi.project.Project;
import com.intellij.openapi.util.Key;
import com.intellij.openapi.vfs.VirtualFile;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiManager;
import com.intellij.psi.search.FileTypeIndex;
import com.intellij.psi.search.GlobalSearchScope;
import com.intellij.psi.util.CachedValue;
import com.intellij.psi.util.CachedValueProvider;
import com.intellij.psi.util.CachedValuesManager;
import com.intellij.psi.util.PsiModificationTracker;
import cool.nofish.mondlanguage.MondFileType;
import cool.nofish.mondlanguage.MondModuleIndex;
import cool.nofish.mondlanguage.MondSymbol;
import cool.nofish.mondlanguage.MondUtil;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.Comparator;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * Project wide export table backing automatic imports.
 *
 * <p>{@code MondModuleIndex.listModules} only walks the configured search directories, which is not enough
 * for "any module in the project". This class scans {@link FileTypeIndex} once per PSI modification and
 * caches the resulting name to module mapping on the project. To stay responsive on very large projects the
 * scan is capped; when the cap is hit the fallback is the configured module scope, computed outside the
 * cache so the result never depends on which file triggered it.
 */
public final class MondAutoImportCandidates {
    public record Candidate(@NotNull String name, @NotNull PsiFile module, @NotNull MondSymbol.Kind kind) {
    }

    private record Index(boolean truncated, @NotNull List<Candidate> candidates) {
    }

    private static final Key<CachedValue<Index>> INDEX_KEY = new Key<>("mond.autoImportIndex");
    /** Upper bound for scanned module files. */
    private static final int MAX_FILES = 2000;
    /** Upper bound for exported candidates; keeps the lookup responsive. */
    private static final int MAX_CANDIDATES = 200;

    private MondAutoImportCandidates() {
    }

    /** Import candidates for {@code context}, excluding its own file. */
    @NotNull
    public static List<Candidate> candidates(@NotNull PsiElement context) {
        Project project = context.getProject();
        if (!MondUtil.settings(project).isAutoImportEnabled()) return List.of();
        Index index = projectIndex(project);
        List<Candidate> source = index.truncated()
                ? fromModules(MondModuleIndex.listModules(context), context.getContainingFile())
                : index.candidates();
        PsiFile current = context.getContainingFile();
        if (current == null) return source;
        VirtualFile currentFile = current.getOriginalFile().getVirtualFile();
        List<Candidate> result = new ArrayList<>(source.size());
        for (Candidate candidate : source) {
            VirtualFile moduleFile = candidate.module().getVirtualFile();
            if (moduleFile != null && moduleFile.equals(currentFile)) continue;
            result.add(candidate);
        }
        return List.copyOf(result);
    }

    @NotNull
    private static Index projectIndex(@NotNull Project project) {
        return CachedValuesManager.getManager(project).getCachedValue(project, INDEX_KEY, () -> {
            List<VirtualFile> files = new ArrayList<>(
                    FileTypeIndex.getFiles(MondFileType.INSTANCE, GlobalSearchScope.allScope(project)));
            files.sort(Comparator.comparing(VirtualFile::getPath));
            boolean truncated = files.size() > MAX_FILES;
            List<Candidate> candidates = new ArrayList<>();
            Map<String, Candidate> unique = new LinkedHashMap<>();
            int scanned = 0;
            for (VirtualFile file : files) {
                if (scanned++ >= MAX_FILES || unique.size() >= MAX_CANDIDATES) {
                    truncated = true;
                    break;
                }
                PsiFile psiFile = PsiManager.getInstance(project).findFile(file);
                if (psiFile == null) continue;
                collect(psiFile, unique);
            }
            candidates.addAll(unique.values());
            return CachedValueProvider.Result.create(new Index(truncated, List.copyOf(candidates)),
                    PsiModificationTracker.MODIFICATION_COUNT, MondUtil.settings(project));
        }, false);
    }

    @NotNull
    private static List<Candidate> fromModules(@NotNull List<PsiFile> modules, @Nullable PsiFile current) {
        Map<String, Candidate> unique = new LinkedHashMap<>();
        VirtualFile currentFile = current == null ? null : current.getOriginalFile().getVirtualFile();
        for (PsiFile module : modules) {
            VirtualFile file = module.getVirtualFile();
            if (currentFile != null && currentFile.equals(file)) continue;
            collect(module, unique);
            if (unique.size() >= MAX_CANDIDATES) break;
        }
        return List.copyOf(unique.values());
    }

    private static void collect(@NotNull PsiFile module, @NotNull Map<String, Candidate> unique) {
        for (MondSymbol exported : MondModuleIndex.exportedSymbols(module)) {
            unique.putIfAbsent(exported.name(), new Candidate(exported.name(), module, exported.kind()));
            if (unique.size() >= MAX_CANDIDATES) return;
        }
    }
}
