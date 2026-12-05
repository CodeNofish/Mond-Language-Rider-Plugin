package cool.nofish.mondlanguage

import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondDocumentationTest : LightPlatformCodeInsightFixture4TestCase() {
    private val provider = MondDocumentationProvider()

    @Test
    fun testFunctionDocumentationContainsSignatureCommentAndExport() {
        val file = myFixture.addFileToProject(
            "Util.mnd",
            "// Doubles the value.\nexport fun twice(x) -> x * 2;\n"
        )

        val declaration = declarationNamed(file, "twice")
        assertNotNull(declaration)
        val generated = provider.generateDoc(declaration!!, null)
        assertNotNull(generated)
        val doc = generated!!
        assertTrue(doc, doc.contains("fun twice(x)"))
        assertTrue(doc, doc.contains("exported"))
        assertTrue(doc, doc.contains("Doubles the value"))
        assertTrue(doc, doc.contains("x"))
    }

    @Test
    fun testFunctionWithoutCommentStillHasSignature() {
        val file = myFixture.addFileToProject("Plain.mnd", "seq ticks() -> yield 1;\n")

        val declaration = declarationNamed(file, "ticks")
        assertNotNull(declaration)
        val generated = provider.generateDoc(declaration!!, null)
        assertNotNull(generated)
        val doc = generated!!
        assertTrue(doc, doc.contains("seq ticks()"))
        assertFalse(doc, doc.contains("exported"))
    }

    @Test
    fun testModuleDocumentationListsExportedSymbols() {
        myFixture.addFileToProject(
            "Util.mnd",
            "export fun twice(x) -> x * 2;\nexport const LIMIT = 3;\nfun hidden() -> 1;\n"
        )
        myFixture.configureByText("Main.mnd", "import Uti<caret>l;\n")

        val generated = provider.generateDoc(elementAtCaret(), null)
        assertNotNull(generated)
        val doc = generated!!
        assertTrue(doc, doc.contains("module Util"))
        assertTrue(doc, doc.contains("Exports"))
        assertTrue(doc, doc.contains("fun twice"))
        assertTrue(doc, doc.contains("const LIMIT"))
        assertFalse(doc, doc.contains("hidden"))
    }

    @Test
    fun testUnresolvedModuleDegradesGracefully() {
        myFixture.configureByText("Main.mnd", "import Mis<caret>sing;\n")

        val generated = provider.generateDoc(elementAtCaret(), null)
        assertNotNull(generated)
        val doc = generated!!
        assertTrue(doc, doc.contains("Module not found"))
    }

    @Test
    fun testQuickNavigateInfoIsSingleLineSignature() {
        val file = myFixture.addFileToProject("Util.mnd", "export fun twice(x) -> x * 2;\n")

        val declaration = declarationNamed(file, "twice")
        assertNotNull(declaration)
        val info = provider.getQuickNavigateInfo(declaration!!, null)
        assertNotNull(info)
        val text = info!!
        assertTrue(text, text.contains("fun twice(x)"))
        assertFalse(text, text.contains("\n"))
    }

    private fun elementAtCaret(): PsiElement {
        val element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset())
        assertNotNull(element)
        return element!!
    }

    private fun declarationNamed(file: PsiFile, name: String): PsiElement? {
        for (declaration in MondUtil.declarationsInFile(file)) {
            if (name == MondUtil.nameOf(declaration)) {
                return declaration
            }
        }
        return null
    }
}
