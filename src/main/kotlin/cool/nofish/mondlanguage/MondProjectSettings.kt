package cool.nofish.mondlanguage

import com.intellij.openapi.components.PersistentStateComponent
import com.intellij.openapi.components.Service
import com.intellij.openapi.components.State
import com.intellij.openapi.components.Storage
import com.intellij.openapi.project.Project
import com.intellij.openapi.util.ModificationTracker
import org.jetbrains.annotations.NotNull

@State(name = "MondProjectSettings", storages = [Storage("mond.xml")])
@Service(Service.Level.PROJECT)
class MondProjectSettings : PersistentStateComponent<MondProjectSettings.State>, ModificationTracker {
    private var state = State()

    companion object {
        private const val MIN_DEPTH = 1
        private const val MAX_DEPTH = 200
        private const val MIN_SCAN_FILES = 100
        private const val MAX_SCAN_FILES = 100_000
        private const val MIN_CANDIDATES = 1
        private const val MAX_CANDIDATES = 5_000

        @JvmStatic
        fun getInstance(@NotNull project: Project): MondProjectSettings =
            project.getService(MondProjectSettings::class.java)
    }

    override fun getState(): State = state

    override fun loadState(state: State) {
        this.state = state
        this.state.normalize()
    }

    @NotNull
    fun getSearchDirectories(): List<String> = state.searchDirectories.toList()

    fun setSearchDirectories(@NotNull directories: List<String>) {
        state.searchDirectories = ArrayList(directories)
        state.normalize()
        state.modificationStamp++
    }

    fun isSearchBesideScript(): Boolean = state.searchBesideScript

    fun setSearchBesideScript(value: Boolean) {
        state.searchBesideScript = value
        state.modificationStamp++
    }

    fun isUseImplicitGlobals(): Boolean = state.useImplicitGlobals

    fun setUseImplicitGlobals(value: Boolean) {
        state.useImplicitGlobals = value
        state.modificationStamp++
    }

    fun isAutoImportEnabled(): Boolean = state.autoImportEnabled

    fun setAutoImportEnabled(value: Boolean) {
        state.autoImportEnabled = value
        state.modificationStamp++
    }

    fun isMakeRootDeclarationsGlobal(): Boolean = state.makeRootDeclarationsGlobal

    fun setMakeRootDeclarationsGlobal(value: Boolean) {
        state.makeRootDeclarationsGlobal = value
        state.modificationStamp++
    }

    @NotNull
    fun getProvidedGlobals(): List<String> = state.providedGlobals.toList()

    fun setProvidedGlobals(@NotNull names: List<String>) {
        state.providedGlobals = ArrayList(names)
        state.normalize()
        state.modificationStamp++
    }

    fun getMemberInferenceDepth(): Int = state.memberInferenceDepth

    fun setMemberInferenceDepth(value: Int) {
        state.memberInferenceDepth = value.coerceIn(MIN_DEPTH, MAX_DEPTH)
        state.modificationStamp++
    }

    fun getModuleSearchDepth(): Int = state.moduleSearchDepth

    fun setModuleSearchDepth(value: Int) {
        state.moduleSearchDepth = value.coerceIn(MIN_DEPTH, MAX_DEPTH)
        state.modificationStamp++
    }

    fun getProjectScanFileLimit(): Int = state.projectScanFileLimit

    fun setProjectScanFileLimit(value: Int) {
        state.projectScanFileLimit = value.coerceIn(MIN_SCAN_FILES, MAX_SCAN_FILES)
        state.modificationStamp++
    }

    fun getImportCandidateLimit(): Int = state.importCandidateLimit

    fun setImportCandidateLimit(value: Int) {
        state.importCandidateLimit = value.coerceIn(MIN_CANDIDATES, MAX_CANDIDATES)
        state.modificationStamp++
    }

    fun getModificationStamp(): Long = state.modificationStamp

    override fun getModificationCount(): Long = state.modificationStamp

    class State {
        @JvmField
        var searchDirectories: MutableList<String> = mutableListOf(".")

        @JvmField
        var searchBesideScript: Boolean = true

        @JvmField
        var useImplicitGlobals: Boolean = false

        @JvmField
        var makeRootDeclarationsGlobal: Boolean = false

        @JvmField
        var autoImportEnabled: Boolean = true

        @JvmField
        var memberInferenceDepth: Int = 40

        @JvmField
        var moduleSearchDepth: Int = 40

        @JvmField
        var projectScanFileLimit: Int = 5000

        @JvmField
        var importCandidateLimit: Int = 200

        @JvmField
        var providedGlobals: MutableList<String> = mutableListOf()

        @JvmField
        var modificationStamp: Long = 0

        fun normalize() {
            if (searchDirectories.isEmpty()) {
                searchDirectories = mutableListOf(".")
            }
            searchDirectories.removeIf { it.isNullOrBlank() }
            providedGlobals.removeIf { it.isNullOrBlank() }
            memberInferenceDepth = memberInferenceDepth.coerceIn(MIN_DEPTH, MAX_DEPTH)
            moduleSearchDepth = moduleSearchDepth.coerceIn(MIN_DEPTH, MAX_DEPTH)
            projectScanFileLimit = projectScanFileLimit.coerceIn(MIN_SCAN_FILES, MAX_SCAN_FILES)
            importCandidateLimit = importCandidateLimit.coerceIn(MIN_CANDIDATES, MAX_CANDIDATES)
        }
    }
}
