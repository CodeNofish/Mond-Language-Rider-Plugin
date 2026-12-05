package cool.nofish.mondlanguage.completion

import com.intellij.openapi.project.Project
import com.intellij.openapi.util.Key
import com.intellij.openapi.vfs.VirtualFile
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiManager
import com.intellij.psi.search.FileTypeIndex
import com.intellij.psi.search.GlobalSearchScope
import com.intellij.psi.util.CachedValue
import com.intellij.psi.util.CachedValueProvider
import com.intellij.psi.util.CachedValuesManager
import com.intellij.psi.util.PsiModificationTracker
import cool.nofish.mondlanguage.MondFileType
import cool.nofish.mondlanguage.MondModuleIndex
import cool.nofish.mondlanguage.MondSymbol
import cool.nofish.mondlanguage.MondUtil

/**
 * Project wide export table backing automatic imports.
 *
 * <p>[MondModuleIndex.listModules] only walks the configured search directories, which is not enough
 * for "any module in the project". This class scans [FileTypeIndex] once per PSI modification and
 * caches the resulting name to module mapping on the project. To stay responsive on very large projects the
 * scan is capped; when the cap is hit the fallback is the configured module scope, computed outside the
 * cache so the result never depends on which file triggered it.
 */
object MondAutoImportCandidates {
    class Candidate(
        private val nameValue: String,
        private val moduleValue: PsiFile,
        private val kindValue: MondSymbol.Kind
    ) {
        fun name(): String = nameValue
        fun module(): PsiFile = moduleValue
        fun kind(): MondSymbol.Kind = kindValue

        override fun equals(other: Any?): Boolean {
            if (this === other) return true
            if (other !is Candidate) return false
            return nameValue == other.nameValue
                    && moduleValue == other.moduleValue
                    && kindValue == other.kindValue
        }

        override fun hashCode(): Int {
            var result = nameValue.hashCode()
            result = 31 * result + moduleValue.hashCode()
            result = 31 * result + kindValue.hashCode()
            return result
        }

        override fun toString(): String =
            "Candidate[name=$nameValue, module=$moduleValue, kind=$kindValue]"
    }

    private class Index(
        private val truncatedValue: Boolean,
        private val candidatesValue: List<Candidate>
    ) {
        fun truncated(): Boolean = truncatedValue
        fun candidates(): List<Candidate> = candidatesValue
    }

    private val INDEX_KEY = Key<CachedValue<Index>>("mond.autoImportIndex")

    /** Import candidates for [context], excluding its own file. */
    @JvmStatic
    fun candidates(context: PsiElement): List<Candidate> {
        val project = context.project
        val settings = MondUtil.settings(project)
        if (!settings.isAutoImportEnabled()) return emptyList()
        val index = projectIndex(project)
        val source = if (index.truncated()) {
            fromModules(MondModuleIndex.listModules(context), context.containingFile, settings.getImportCandidateLimit())
        } else {
            index.candidates()
        }
        val current = context.containingFile ?: return source
        val currentFile = current.originalFile.virtualFile
        val result = ArrayList<Candidate>(source.size)
        for (candidate in source) {
            val moduleFile = candidate.module().virtualFile
            if (moduleFile != null && moduleFile == currentFile) continue
            result.add(candidate)
        }
        return result.toList()
    }

    private fun projectIndex(project: Project): Index {
        val provider = CachedValueProvider<Index> {
            val settings = MondUtil.settings(project)
            val maxFiles = settings.getProjectScanFileLimit()
            val maxCandidates = settings.getImportCandidateLimit()
            val files = ArrayList<VirtualFile>(
                FileTypeIndex.getFiles(MondFileType.INSTANCE, GlobalSearchScope.allScope(project))
            )
            files.sortWith(compareBy { it.path })
            var truncated = files.size > maxFiles
            val candidates = ArrayList<Candidate>()
            val unique = LinkedHashMap<String, Candidate>()
            var scanned = 0
            for (file in files) {
                if (scanned++ >= maxFiles || unique.size >= maxCandidates) {
                    truncated = true
                    break
                }
                val psiFile = PsiManager.getInstance(project).findFile(file) ?: continue
                collect(psiFile, unique, maxCandidates)
            }
            candidates.addAll(unique.values)
            CachedValueProvider.Result.create(
                Index(truncated, candidates.toList()),
                PsiModificationTracker.MODIFICATION_COUNT,
                MondUtil.settings(project)
            )
        }
        return CachedValuesManager.getManager(project).getCachedValue(project, INDEX_KEY, provider, false)
    }

    private fun fromModules(modules: List<PsiFile>, current: PsiFile?, maxCandidates: Int): List<Candidate> {
        val unique = LinkedHashMap<String, Candidate>()
        val currentFile = current?.originalFile?.virtualFile
        for (module in modules) {
            val file = module.virtualFile
            if (currentFile != null && currentFile == file) continue
            collect(module, unique, maxCandidates)
            if (unique.size >= maxCandidates) break
        }
        return unique.values.toList()
    }

    private fun collect(module: PsiFile, unique: MutableMap<String, Candidate>, maxCandidates: Int) {
        for (exported in MondModuleIndex.exportedSymbols(module)) {
            unique.putIfAbsent(exported.name(), Candidate(exported.name(), module, exported.kind()))
            if (unique.size >= maxCandidates) return
        }
    }
}
