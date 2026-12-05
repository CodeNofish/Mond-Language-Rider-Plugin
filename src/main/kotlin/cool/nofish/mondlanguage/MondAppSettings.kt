package cool.nofish.mondlanguage

import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.components.PersistentStateComponent
import com.intellij.openapi.components.Service
import com.intellij.openapi.components.State
import com.intellij.openapi.components.Storage
import org.jetbrains.annotations.NotNull

/** Application-wide settings that are not tied to a single project. */
@Service(Service.Level.APP)
@State(name = "MondApplicationSettings", storages = [Storage("mond-app.xml")])
class MondAppSettings : PersistentStateComponent<MondAppSettings.State> {
    private var state = State()

    enum class LanguageMode {
        AUTO, ENGLISH, CHINESE;

        companion object {
            @JvmStatic
            fun of(name: String?): LanguageMode = entries.firstOrNull { it.name == name } ?: ENGLISH
        }
    }

    companion object {
        @JvmStatic
        fun getInstance(): MondAppSettings =
            ApplicationManager.getApplication().getService(MondAppSettings::class.java)
    }

    override fun getState(): State = state

    override fun loadState(state: State) {
        this.state = state
        this.state.normalize()
    }

    @NotNull
    fun getLanguageMode(): LanguageMode = LanguageMode.of(state.languageMode)

    fun setLanguageMode(@NotNull mode: LanguageMode) {
        state.languageMode = mode.name
    }

    class State {
        @JvmField
        var languageMode: String = LanguageMode.ENGLISH.name

        fun normalize() {
            languageMode = LanguageMode.of(languageMode).name
        }
    }
}
