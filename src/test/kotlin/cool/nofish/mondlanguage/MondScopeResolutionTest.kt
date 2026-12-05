package cool.nofish.mondlanguage

import com.intellij.psi.PsiElement
import com.intellij.psi.util.PsiTreeUtil
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.psi.MondFunctionDeclaration
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondScopeResolutionTest : LightPlatformCodeInsightFixture4TestCase() {
    @Test
    fun testBlockScopeShadowsOuterDeclaration() {
        myFixture.configureByText("Scope.mnd",
            "var value = 1;\nfun demo() { var value = 2; val<caret>ue; }\n")

        val symbols = MondScopeResolver.resolve(elementAtCaret(), "value")
        assertFalse(symbols.isEmpty())
        val target = symbols[0].declaration()
        assertNotNull(target)
        assertNotNull(PsiTreeUtil.getParentOfType(target, MondFunctionDeclaration::class.java))
    }

    @Test
    fun testOuterScopeIsVisibleAfterBlock() {
        myFixture.configureByText("Scope.mnd",
            "var outer = 1;\nfun demo() { { var inner = 2; } out<caret>er; }\n")

        val symbols = MondScopeResolver.resolve(elementAtCaret(), "outer")
        assertFalse(symbols.isEmpty())
        val target = symbols[0].declaration()
        assertNotNull(target)
        assertNull(PsiTreeUtil.getParentOfType(target, MondFunctionDeclaration::class.java))
    }

    @Test
    fun testInnerScopeIsNotVisibleOutsideBlock() {
        myFixture.configureByText("Scope.mnd",
            "fun demo() { { var inner = 2; } inn<caret>er; }\n")

        assertTrue(MondScopeResolver.resolve(elementAtCaret(), "inner").isEmpty())
    }

    private fun elementAtCaret(): PsiElement {
        val element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset())
        assertNotNull(element)
        return element!!
    }
}
