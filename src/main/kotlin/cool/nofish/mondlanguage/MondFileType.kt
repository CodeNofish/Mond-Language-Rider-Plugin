package cool.nofish.mondlanguage

import com.intellij.openapi.fileTypes.LanguageFileType
import javax.swing.Icon

class MondFileType private constructor() : LanguageFileType(MondLanguage.INSTANCE) {
    companion object {
        @JvmField
        val INSTANCE = MondFileType()

        @JvmField
        val DEFAULT_EXTENSION = "mnd"

        @JvmField
        val EXTENSIONS: List<String> = listOf(DEFAULT_EXTENSION, "mond")
    }

    override fun getName(): String = "Mond file"

    override fun getDescription(): String = "Mond script"

    override fun getDefaultExtension(): String = DEFAULT_EXTENSION

    override fun getIcon(): Icon? = MondIcons.FILE
}
