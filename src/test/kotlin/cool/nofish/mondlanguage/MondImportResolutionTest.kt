package cool.nofish.mondlanguage

import com.intellij.psi.PsiElement
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.psi.MondConstBinding
import cool.nofish.mondlanguage.psi.MondFunctionDeclaration
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Test

class MondImportResolutionTest : LightPlatformCodeInsightFixture4TestCase() {
    @Test
    fun testQualifiedExportResolution() {
        myFixture.addFileToProject("Util.mnd", "export fun clamp(v, min, max) -> v;\n")
        myFixture.configureByText(
            "Main.mnd",
            "import Util;\nvar result = Util.cl<caret>amp(1, 2, 3);\n"
        )

        val target = MondReference.qualified(elementAtCaret(), "clamp").resolve()
        assertNotNull(target)
        assertInstanceOf(target, MondFunctionDeclaration::class.java)
        assertEquals("Util.mnd", target!!.getContainingFile()!!.getName())
    }

    @Test
    fun testFromImportAliasResolution() {
        myFixture.addFileToProject("Constants.mnd", "export const pi = 3;\n")
        myFixture.configureByText(
            "Main.mnd",
            "from Constants import { pi: p };\nvar result = <caret>p;\n"
        )

        val symbols = MondScopeResolver.resolve(elementAtCaret(), "p")
        assertFalse(symbols.isEmpty())
        val target = symbols[0].navigationElement()
        assertNotNull(target)
        assertInstanceOf(target, MondConstBinding::class.java)
        assertEquals("Constants.mnd", target!!.getContainingFile()!!.getName())
    }

    private fun elementAtCaret(): PsiElement {
        val element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset())
        assertNotNull(element)
        return element!!
    }
}
