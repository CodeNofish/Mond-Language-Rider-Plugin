package cool.nofish.mondlanguage

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.completion.MondImportInsertion
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondAutoImportTest : LightPlatformCodeInsightFixture4TestCase() {
    override fun tearDown() {
        MondProjectSettings.getInstance(getProject()).setAutoImportEnabled(true)
        super.tearDown()
    }

    @Test
    fun testCrossModuleCandidateAppears() {
        myFixture.addFileToProject(
            "Constants.mnd",
            "export fun greet() { return 1; }\nexport fun greeting() { return 2; }\n"
        )
        myFixture.configureByText(MondFileType.INSTANCE, "var value = gre<caret>;\n")
        myFixture.completeBasic()

        val strings = myFixture.getLookupElementStrings()
        assertNotNull(strings)
        assertEquals(strings.toString(), 1L, strings!!.stream().filter { it == "greet" }.count())
        assertTrue(strings.toString(), strings.contains("greeting"))
    }

    @Test
    fun testDisabledSwitchHidesCandidates() {
        MondProjectSettings.getInstance(getProject()).setAutoImportEnabled(false)
        myFixture.addFileToProject("Constants.mnd", "export fun greet() { return 1; }\n")
        myFixture.configureByText(MondFileType.INSTANCE, "var value = gre<caret>;\n")
        myFixture.completeBasic()

        val strings = myFixture.getLookupElementStrings()
        assertTrue(strings == null || strings.stream().noneMatch { it == "greet" })
    }

    @Test
    fun testInsertAfterLastImport() {
        myFixture.addFileToProject("Constants.mnd", "export fun greet() { return 1; }\n")
        myFixture.configureByText(MondFileType.INSTANCE, "import Util;\n\nvar value = 1;\n")

        MondImportInsertion.insert(myFixture.getFile(), "greet", "Constants", null)

        val text = myFixture.getFile().getText()
        assertTrue(text, Regex(".*from Constants import \\{\\s*greet\\s*\\};.*", RegexOption.DOT_MATCHES_ALL).matches(text))
        assertTrue(text, text.indexOf("from Constants") > text.indexOf("import Util"))
    }

    @Test
    fun testExistingFromImportIsMerged() {
        myFixture.addFileToProject(
            "Util.mnd",
            "export fun alpha() { return 1; }\nexport fun beta() { return 2; }\n"
        )
        myFixture.configureByText(MondFileType.INSTANCE, "from Util import { alpha };\n\nvar value = 1;\n")

        MondImportInsertion.insert(myFixture.getFile(), "beta", "Util", null)

        val text = myFixture.getFile().getText()
        assertTrue(text, text.contains("alpha, beta"))
        assertEquals(1, countOccurrences(text, "from Util"))
    }

    @Test
    fun testRepeatedInsertionIsIdempotent() {
        myFixture.addFileToProject("Constants.mnd", "export fun greet() { return 1; }\n")
        myFixture.configureByText(MondFileType.INSTANCE, "var value = 1;\n")

        MondImportInsertion.insert(myFixture.getFile(), "greet", "Constants", null)
        MondImportInsertion.insert(myFixture.getFile(), "greet", "Constants", null)

        val text = myFixture.getFile().getText()
        assertEquals(1, countOccurrences(text, "greet"))
    }

    @Test
    fun testNoImportInsertedInsideMemberAccess() {
        myFixture.addFileToProject("Constants.mnd", "export fun greet() { return 1; }\n")
        myFixture.configureByText(MondFileType.INSTANCE, "var value = Math.<caret>\n")
        myFixture.completeBasic()

        val strings = myFixture.getLookupElementStrings()
        assertNotNull(strings)
        assertTrue(strings.toString(), strings!!.contains("abs"))
        assertFalse(strings.toString(), strings.contains("greet"))
    }

    private fun countOccurrences(text: String, needle: String): Int {
        var count = 0
        var index = 0
        while (true) {
            val found = text.indexOf(needle, index)
            if (found < 0) return count
            count++
            index = found + needle.length
        }
    }
}
