package cool.nofish.mondlanguage

import java.util.Locale
import java.util.ResourceBundle
import java.util.concurrent.ConcurrentHashMap

/**
 * User-facing Mond text. English is the base bundle; `MondMessages_zh.properties` provides the
 * Chinese translation. `AUTO` follows the system locale and falls back to English for any locale
 * other than Chinese.
 */
object MondI18n {
    private const val BUNDLE_NAME = "messages.MondMessages"
    private val bundles = ConcurrentHashMap<Locale, ResourceBundle>()

    @JvmStatic
    fun currentLocale(): Locale = when (MondAppSettings.getInstance().getLanguageMode()) {
        MondAppSettings.LanguageMode.CHINESE -> Locale.SIMPLIFIED_CHINESE
        MondAppSettings.LanguageMode.ENGLISH -> Locale.ENGLISH
        MondAppSettings.LanguageMode.AUTO -> {
            val system = Locale.getDefault()
            if (system.language.equals("zh", ignoreCase = true)) Locale.SIMPLIFIED_CHINESE else Locale.ENGLISH
        }
    }

    @JvmStatic
    fun message(key: String, vararg args: Any?): String {
        val locale = currentLocale()
        val bundle = bundles.computeIfAbsent(locale) { ResourceBundle.getBundle(BUNDLE_NAME, it) }
        val pattern = bundle.getString(key)
        return if (args.isEmpty()) pattern else String.format(locale, pattern, *args)
    }

    @JvmStatic
    fun isChinese(): Boolean = currentLocale().language.equals("zh", ignoreCase = true)
}
