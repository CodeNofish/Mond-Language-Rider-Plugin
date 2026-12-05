package cool.nofish.mondlanguage

import com.intellij.openapi.editor.Document
import com.intellij.openapi.vfs.VirtualFile
import com.intellij.psi.PsiFile
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.intentions.MondCreateModuleIntention
import cool.nofish.mondlanguage.intentions.MondExportIntention
import cool.nofish.mondlanguage.intentions.MondExtractFunctionIntention
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondIntentionTest : LightPlatformCodeInsightFixture4TestCase() {

    @Test
    fun testExportIntentionWrapsFunction() {
        val text = "fun helper() {\n}\n"
        myFixture.configureByText(MondFileType.INSTANCE, text)
        moveCaretTo("helper")

        val intention = MondExportIntention()
        assertTrue(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()))
        intention.invoke(getProject(), myFixture.getEditor(), myFixture.getFile())

        assertEquals("export fun helper() {\n}\n", text())
    }

    @Test
    fun testExportIntentionKeepsDecorators() {
        myFixture.configureByText(MondFileType.INSTANCE, "@decorate\nfun helper() {\n}\n")
        moveCaretTo("helper")

        val intention = MondExportIntention()
        assertTrue(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()))
        intention.invoke(getProject(), myFixture.getEditor(), myFixture.getFile())

        assertEquals("@decorate\nexport fun helper() {\n}\n", text())
    }

    @Test
    fun testExportIntentionSkipsVariables() {
        myFixture.configureByText(MondFileType.INSTANCE, "var value = 1;\n")
        moveCaretTo("value")

        val intention = MondExportIntention()
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()))
    }

    @Test
    fun testExportIntentionSkipsNestedFunctions() {
        myFixture.configureByText(MondFileType.INSTANCE, "fun outer() {\n    fun inner() {\n    }\n}\n")
        moveCaretTo("inner")

        val intention = MondExportIntention()
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()))
    }

    @Test
    fun testExportIntentionSkipsAlreadyExported() {
        myFixture.configureByText(MondFileType.INSTANCE, "export fun helper() {\n}\n")
        moveCaretTo("helper")

        val intention = MondExportIntention()
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()))
    }

    @Test
    fun testExtractFunctionUsesFreeVariablesAsParameters() {
        val prefix = "fun outer() {\n    var count = 1;\n    "
        val statement = "printLn(count);"
        val suffix = "\n}\n"
        myFixture.configureByText(MondFileType.INSTANCE, prefix + statement + suffix)
        select(prefix.length, prefix.length + statement.length)

        val intention = MondExtractFunctionIntention()
        assertTrue(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()))
        intention.invoke(getProject(), myFixture.getEditor(), myFixture.getFile())

        val result = text()
        assertTrue(result, result.contains("extracted(count);"))
        assertTrue(result, result.contains("fun extracted(count) {"))
        assertTrue(result, result.contains("printLn(count);"))
    }

    @Test
    fun testExtractFunctionRejectsFlowControl() {
        val prefix = "fun outer() {\n    "
        val statement = "return 1;"
        myFixture.configureByText(MondFileType.INSTANCE, prefix + statement + "\n}\n")
        select(prefix.length, prefix.length + statement.length)

        val intention = MondExtractFunctionIntention()
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()))
    }

    @Test
    fun testExtractFunctionRejectsPartialStatements() {
        val prefix = "fun outer() {\n    var count = 1;\n    printLn(count);\n}\n"
        myFixture.configureByText(MondFileType.INSTANCE, prefix)
        val start = prefix.indexOf("printLn")
        select(start, start + 4)

        val intention = MondExtractFunctionIntention()
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()))
    }

    @Test
    fun testCreateModuleIntentionCreatesFile() {
        myFixture.configureByText(MondFileType.INSTANCE, "import MissingModule;\n")
        moveCaretTo("MissingModule")

        val intention = MondCreateModuleIntention()
        assertTrue(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()))
        intention.invoke(getProject(), myFixture.getEditor(), myFixture.getFile())

        val directory: VirtualFile? = myFixture.getFile().getVirtualFile()?.getParent()
        assertNotNull(directory)
        assertNotNull(directory!!.findChild("MissingModule.mnd"))
    }

    @Test
    fun testCreateModuleIntentionSkipsResolvedModules() {
        myFixture.addFileToProject("Existing.mnd", "export const VALUE = 1;\n")
        myFixture.configureByText(MondFileType.INSTANCE, "import Existing;\n")
        moveCaretTo("Existing")

        val intention = MondCreateModuleIntention()
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()))
    }

    private fun moveCaretTo(marker: String) {
        val offset = text().indexOf(marker)
        assertTrue("missing marker " + marker, offset >= 0)
        myFixture.getEditor().getCaretModel().moveToOffset(offset)
    }

    private fun select(start: Int, end: Int) {
        myFixture.getEditor().getSelectionModel().setSelection(start, end)
    }

    private fun text(): String = getEditorText()

    private fun getEditorText(): String {
        val file = myFixture.getFile()
        assertNotNull(file)
        val document: Document = myFixture.getEditor().getDocument()
        return document.getText()
    }
}
