package cool.nofish.mondlanguage

import com.intellij.lang.Language
import org.jetbrains.annotations.NotNull

class MondLanguage private constructor() : Language("Mond") {
    companion object {
        @JvmField
        val INSTANCE = MondLanguage()
    }

    @NotNull
    override fun getDisplayName(): String = "Mond"
}
