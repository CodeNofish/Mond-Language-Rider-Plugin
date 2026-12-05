package cool.nofish.mondlanguage

import com.intellij.openapi.command.WriteCommandAction
import com.intellij.psi.PsiFile
import com.intellij.psi.codeStyle.CodeStyleManager
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class MondFormatterTest : LightPlatformCodeInsightFixture4TestCase() {

    private fun reformat(text: String): String {
        val file = myFixture.configureByText(MondFileType.INSTANCE, text)
        WriteCommandAction.runWriteCommandAction(getProject()) {
            CodeStyleManager.getInstance(getProject()).reformat(file)
        }
        return file.getText()
    }

    @Test
    fun testBlockIsExpandedAndIndented() {
        val formatted = reformat("fun f(){var a=1;return a;}")
        assertEquals("fun f() {\n    var a = 1;\n    return a;\n}", formatted)
    }

    @Test
    fun testSpacingOfOperatorsAndCalls() {
        val formatted = reformat("var x=1+2*3;\nvar y=f(x, 4);\n")
        assertTrue(formatted, formatted.contains("var x = 1 + 2 * 3;"))
        assertTrue(formatted, formatted.contains("var y = f(x, 4);"))
    }

    @Test
    fun testArrowBodyIsNotExpanded() {
        val formatted = reformat("fun twice(x)->x*2;")
        assertEquals("fun twice(x) -> x * 2;", formatted)
    }

    @Test
    fun testFormattingIsIdempotent() {
        val once = reformat("if(x){printLn(\"a\");}else{printLn(\"b\");}")
        val twice = reformat(once)
        assertEquals(once, twice)
    }

    @Test
    fun testObjectLiteralSpacing() {
        val formatted = reformat("var config={retries:3,timeout:1000};")
        assertTrue(formatted, formatted.contains("{ retries: 3, timeout: 1000 }"))
    }
}
