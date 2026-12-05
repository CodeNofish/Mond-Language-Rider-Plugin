package cool.nofish.mondlanguage

import com.intellij.openapi.command.WriteCommandAction
import com.intellij.openapi.util.Computable
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondReferenceTest : LightPlatformCodeInsightFixture4TestCase() {
    @Test
    fun testModuleReferenceResolvesAcrossFiles() {
        myFixture.addFileToProject("Util.mnd", "export fun clamp(v) -> v;\n")
        myFixture.configureByText("Main.mnd", "import Ut<caret>il;\n")

        val target = MondReference.module(elementAtCaret(), "Util").resolve()
        assertNotNull(target)
        assertInstanceOf(target, PsiFile::class.java)
        assertEquals("Util.mnd", target!!.getContainingFile().getName())
    }

    @Test
    fun testModuleReferenceRenameUpdatesImport() {
        myFixture.addFileToProject("Util.mnd", "export fun clamp(v) -> v;\n")
        myFixture.configureByText("Main.mnd", "import Ut<caret>il;\n")

        WriteCommandAction.runWriteCommandAction<Void>(getProject(), Computable<Void> {
            MondReference.module(elementAtCaret(), "Util").handleElementRename("Common")
            null
        })

        assertTrue(myFixture.getFile().getText().contains("import Common;"))
    }

    private fun elementAtCaret(): PsiElement {
        val element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset())
        assertNotNull(element)
        return element!!
    }
}
