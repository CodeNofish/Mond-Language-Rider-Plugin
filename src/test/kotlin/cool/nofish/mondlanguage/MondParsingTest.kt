package cool.nofish.mondlanguage

import com.intellij.psi.PsiElement
import com.intellij.psi.PsiErrorElement
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondParsingTest : LightPlatformCodeInsightFixture4TestCase() {
    override fun getTestDataPath(): String = "src/test/testData"

    @Test
    fun testComprehensiveSample() {
        val file = myFixture.configureByFiles("parser/sample.mnd", "parser/Util.mnd",
            "parser/Constants.mnd")[0]
        assertNotNull(file)
        val errors = errorElements(file)
        val detail = errors.stream()
            .map { error -> error.getTextRange().toString() + " " + error.getErrorDescription() }
            .reduce { a, b -> a + "; " + b }
            .orElse("")
        assertTrue("Mond sample must parse without error elements: " + errors + " at " + detail, errors.isEmpty())

        val diagnostics = MondFileAnalysis.diagnostics(file)
        assertTrue("Mond sample must be semantically clean: " + diagnostics, diagnostics.isEmpty())
    }

    private fun errorElements(element: PsiElement): List<PsiErrorElement> {
        val result: MutableList<PsiErrorElement> = ArrayList()
        if (element is PsiErrorElement) result.add(element)
        for (child in element.getChildren()) result.addAll(errorElements(child))
        return result
    }
}
