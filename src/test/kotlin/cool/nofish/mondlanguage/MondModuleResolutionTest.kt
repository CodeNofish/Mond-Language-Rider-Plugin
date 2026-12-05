package cool.nofish.mondlanguage

import com.intellij.psi.PsiElement
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondModuleResolutionTest : LightPlatformCodeInsightFixture4TestCase() {
    override fun tearDown() {
        val settings = MondProjectSettings.getInstance(getProject())
        settings.setSearchDirectories(listOf("."))
        settings.setSearchBesideScript(true)
        super.tearDown()
    }

    @Test
    fun testScriptDirectoryIsSearchedFirstForMnd() {
        myFixture.addFileToProject("Util.mnd", "export fun clamp(v) -> v;\n")
        myFixture.configureByText("Main.mnd", "import Uti<caret>l;\n")

        val files = MondModuleIndex.resolveModule(elementAtCaret(), "Util")
        assertFalse(files.isEmpty())
        assertEquals("Util.mnd", files[0].getName())
    }

    @Test
    fun testMondExtensionIsStillSupported() {
        myFixture.addFileToProject("Util.mond", "export fun clamp(v) -> v;\n")
        myFixture.configureByText("Main.mnd", "import \"Util.<caret>mond\";\n")

        val files = MondModuleIndex.resolveModule(elementAtCaret(), "Util.mond")
        assertFalse(files.isEmpty())
        assertEquals("Util.mond", files[0].getName())
    }

    @Test
    fun testModulesInUnconfiguredSubdirectoriesAreNotFound() {
        myFixture.addFileToProject("nested/Util.mnd", "export fun clamp(v) -> v;\n")
        myFixture.configureByText("Main.mnd", "import Uti<caret>l;\n")

        assertTrue(MondModuleIndex.resolveModule(elementAtCaret(), "Util").isEmpty())
    }

    @Test
    fun testImportBindingNameValidation() {
        assertTrue(MondModuleIndex.isValidBoundName("Util"))
        assertTrue(MondModuleIndex.isValidBoundName("Util_2"))
        assertFalse(MondModuleIndex.isValidBoundName("_Util"))
        assertFalse(MondModuleIndex.isValidBoundName("util"))
        assertFalse(MondModuleIndex.isValidBoundName("My-Util"))
    }

    private fun elementAtCaret(): PsiElement {
        val element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset())
        assertNotNull(element)
        return element!!
    }
}
