package cool.nofish.mondlanguage

import com.intellij.psi.PsiElement
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.completion.MondCompletionContext
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Test

class MondCompletionContextTest : LightPlatformCodeInsightFixture4TestCase() {
    private fun detect(text: String): MondCompletionContext.Kind {
        myFixture.configureByText(MondFileType.INSTANCE, text)
        val offset = maxOf(0, myFixture.getCaretOffset() - 1)
        val leaf = myFixture.getFile().findElementAt(offset)
        assertNotNull(leaf)
        return MondCompletionContext.detect(leaf)
    }

    @Test
    fun testModuleReference() {
        assertEquals(MondCompletionContext.Kind.MODULE_REFERENCE, detect("import Util<caret>;\n"))
    }

    @Test
    fun testImportBinding() {
        assertEquals(
            MondCompletionContext.Kind.IMPORT_BINDING,
            detect("from Util import { alph<caret> };\n")
        )
    }

    @Test
    fun testMemberAccess() {
        assertEquals(MondCompletionContext.Kind.MEMBER, detect("var x = Math.ab<caret>;\n"))
    }

    @Test
    fun testMemberAccessAfterCall() {
        assertEquals(MondCompletionContext.Kind.MEMBER, detect("var x = foo().bar<caret>;\n"))
        myFixture.configureByText(MondFileType.INSTANCE, "var x = foo().bar<caret>;\n")
        val leaf = myFixture.getFile().findElementAt(myFixture.getCaretOffset() - 1)
        assertNull(MondCompletionContext.qualifierText(leaf))
    }

    @Test
    fun testDecorator() {
        assertEquals(MondCompletionContext.Kind.DECORATOR, detect("@wrap<caret>\nfun target() {}\n"))
    }

    @Test
    fun testDecoratorArgumentIsCallArgument() {
        assertEquals(
            MondCompletionContext.Kind.CALL_ARGUMENT,
            detect("@wrap(arg<caret>)\nfun target() {}\n")
        )
    }

    @Test
    fun testObjectKey() {
        assertEquals(MondCompletionContext.Kind.OBJECT_KEY, detect("var o = { ke<caret> };\n"))
    }

    @Test
    fun testObjectValueIsNotKey() {
        assertEquals(MondCompletionContext.Kind.GENERAL, detect("var o = { key: val<caret> };\n"))
    }

    @Test
    fun testStringIndex() {
        assertEquals(MondCompletionContext.Kind.OBJECT_KEY, detect("var o = {};\nvar v = o[\"__a<caret>\"];\n"))
    }

    @Test
    fun testCallArgument() {
        assertEquals(MondCompletionContext.Kind.CALL_ARGUMENT, detect("print(x<caret>);\n"))
    }

    @Test
    fun testGeneral() {
        assertEquals(MondCompletionContext.Kind.GENERAL, detect("fun test() { int<caret> }\n"))
    }

    @Test
    fun testComment() {
        assertEquals(MondCompletionContext.Kind.NONE, detect("var a = 1;\n// note<caret>\n"))
    }

    @Test
    fun testString() {
        assertEquals(MondCompletionContext.Kind.NONE, detect("var s = \"abc<caret>\";\n"))
    }

    @Test
    fun testQualifierText() {
        myFixture.configureByText(MondFileType.INSTANCE, "var x = Math.ab<caret>;\n")
        val leaf = myFixture.getFile().findElementAt(myFixture.getCaretOffset() - 1)
        assertEquals("Math", MondCompletionContext.qualifierText(leaf))
        assertNotNull(MondCompletionContext.qualifierLeaf(leaf))
    }
}
