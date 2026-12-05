package cool.nofish.mondlanguage.runtime

import com.intellij.openapi.components.PersistentStateComponent
import com.intellij.openapi.components.Service
import com.intellij.openapi.components.State
import com.intellij.openapi.components.Storage
import com.intellij.openapi.project.Project
import org.jetbrains.annotations.NotNull

/** Project settings for running, REPL and remote debugging Mond scripts. */
@Service(Service.Level.PROJECT)
@State(name = "MondRuntimeSettings", storages = [Storage("mond-runtime.xml")])
class MondRuntimeSettings : PersistentStateComponent<MondRuntimeSettings.State> {
    private var state = State()

    companion object {
        @JvmStatic
        fun getInstance(@NotNull project: Project): MondRuntimeSettings =
            project.getService(MondRuntimeSettings::class.java)
    }

    override fun getState(): State = state

    override fun loadState(state: State) {
        this.state = state
        this.state.normalize()
    }

    @NotNull
    fun getInterpreterPath(): String = state.interpreterPath

    fun setInterpreterPath(@NotNull value: String) {
        state.interpreterPath = value.trim()
    }

    @NotNull
    fun getReplArguments(): String = state.replArguments

    fun setReplArguments(@NotNull value: String) {
        state.replArguments = value.trim()
    }

    @NotNull
    fun getUnityExecutablePath(): String = state.unityExecutablePath

    fun setUnityExecutablePath(@NotNull value: String) {
        state.unityExecutablePath = value.trim()
    }

    fun getDebuggerPort(): Int = state.debuggerPort

    fun setDebuggerPort(value: Int) {
        state.debuggerPort = value.coerceIn(1, 65535)
    }

    fun isUnityIntegrationEnabled(): Boolean = state.unityIntegrationEnabled

    fun setUnityIntegrationEnabled(value: Boolean) {
        state.unityIntegrationEnabled = value
    }

    class State {
        @JvmField
        var interpreterPath: String = ""

        @JvmField
        var replArguments: String = "--repl"

        @JvmField
        var unityExecutablePath: String = ""

        @JvmField
        var debuggerPort: Int = 1597

        @JvmField
        var unityIntegrationEnabled: Boolean = true

        fun normalize() {
            debuggerPort = debuggerPort.coerceIn(1, 65535)
            if (replArguments.isBlank()) replArguments = "--repl"
        }
    }
}
