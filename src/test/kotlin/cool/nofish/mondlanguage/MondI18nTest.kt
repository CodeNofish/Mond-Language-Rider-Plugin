package cool.nofish.mondlanguage

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertEquals
import org.junit.Test
import java.util.Locale

class MondI18nTest : LightPlatformCodeInsightFixture4TestCase() {

    @Test
    fun testLanguageModes() {
        val settings = MondAppSettings.getInstance()
        val original = settings.getLanguageMode()
        try {
            settings.setLanguageMode(MondAppSettings.LanguageMode.ENGLISH)
            assertEquals("Exports", MondI18n.message("doc.exports"))

            settings.setLanguageMode(MondAppSettings.LanguageMode.CHINESE)
            assertEquals("导出内容", MondI18n.message("doc.exports"))

            settings.setLanguageMode(MondAppSettings.LanguageMode.AUTO)
            val expected = if (Locale.getDefault().language.equals("zh", ignoreCase = true)) {
                "导出内容"
            } else {
                "Exports"
            }
            assertEquals(expected, MondI18n.message("doc.exports"))
        } finally {
            settings.setLanguageMode(original)
        }
    }

    @Test
    fun testConfigurableLimits() {
        val settings = MondProjectSettings.getInstance(project)
        assertEquals(40, settings.getMemberInferenceDepth())
        assertEquals(5000, settings.getProjectScanFileLimit())
        assertEquals(200, settings.getImportCandidateLimit())

        val originalDepth = settings.getMemberInferenceDepth()
        val originalScan = settings.getProjectScanFileLimit()
        val originalCandidates = settings.getImportCandidateLimit()
        try {
            settings.setMemberInferenceDepth(0)
            settings.setProjectScanFileLimit(1)
            settings.setImportCandidateLimit(99999)
            assertEquals(1, settings.getMemberInferenceDepth())
            assertEquals(100, settings.getProjectScanFileLimit())
            assertEquals(5000, settings.getImportCandidateLimit())
        } finally {
            settings.setMemberInferenceDepth(originalDepth)
            settings.setProjectScanFileLimit(originalScan)
            settings.setImportCandidateLimit(originalCandidates)
        }
    }
}
