package cool.nofish.mondlanguage

import com.intellij.codeInsight.editorActions.TypedHandlerDelegate
import com.intellij.openapi.command.WriteCommandAction
import com.intellij.openapi.editor.Document
import com.intellij.psi.PsiDocumentManager
import com.intellij.psi.PsiFile
import com.intellij.psi.util.PsiTreeUtil
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.editor.MondBraceMatcher
import cool.nofish.mondlanguage.editor.MondTypedHandler
import cool.nofish.mondlanguage.psi.MondBlock
import cool.nofish.mondlanguage.psi.MondTypes
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondEditorBehaviorTest : LightPlatformCodeInsightFixture4TestCase() {

    private val typedHandler = MondTypedHandler()

    @Test
    fun testBraceMatcherPairsAllBrackets() {
        val matcher = MondBraceMatcher()
        assertEquals(3, matcher.getPairs().size)
        assertTrue(matcher.isPairedBracesAllowedBeforeType(MondTypes.LBRACE, MondTypes.SEMICOLON))
        assertTrue(matcher.isPairedBracesAllowedBeforeType(MondTypes.LPAREN, MondTypes.COMMA))
        assertFalse(matcher.isPairedBracesAllowedBeforeType(MondTypes.LBRACE, MondTypes.IDENTIFIER))
    }

    @Test
    fun testBraceMatcherFindsBlockStart() {
        val file = myFixture.configureByText(MondFileType.INSTANCE, "fun demo() {\n    printLn(1);\n}\n")
        val brace = file.getText().indexOf('{')
        val block = PsiTreeUtil.findChildOfType(file, MondBlock::class.java)
        assertNotNull(block)
        assertEquals(block!!.getTextRange().getStartOffset(), MondBraceMatcher().getCodeConstructStart(file, brace))
    }

    @Test
    fun testTypedHandlerClosesStringLiteral() {
        val file = myFixture.configureByText(MondFileType.INSTANCE, "var greeting = ;\n")
        simulateTyping(file, file.getText().indexOf(';'), "\"")

        assertEquals(TypedHandlerDelegate.Result.STOP, charTyped(file, '"'))
        assertEquals("var greeting = \"\";\n", document().getText())
    }

    @Test
    fun testTypedHandlerDoesNotNestQuotes() {
        val file = myFixture.configureByText(MondFileType.INSTANCE, "var greeting = ;\n")
        simulateTyping(file, file.getText().indexOf(';'), "\"\"")

        assertEquals(TypedHandlerDelegate.Result.CONTINUE, charTyped(file, '"'))
        assertEquals("var greeting = \"\";\n", document().getText())
    }

    @Test
    fun testTypedHandlerSkipsExistingClosingBrace() {
        val file = myFixture.configureByText(MondFileType.INSTANCE, "fun demo() {}\n")
        simulateTyping(file, file.getText().indexOf('}'), "}")

        assertEquals(TypedHandlerDelegate.Result.STOP, charTyped(file, '}'))
        assertEquals("fun demo() {}\n", document().getText())
    }

    @Test
    fun testTypedHandlerSkipsExistingClosingParenthesis() {
        val file = myFixture.configureByText(MondFileType.INSTANCE, "printLn();\n")
        simulateTyping(file, file.getText().indexOf(')'), ")")

        assertEquals(TypedHandlerDelegate.Result.STOP, charTyped(file, ')'))
        assertEquals("printLn();\n", document().getText())
    }

    private fun simulateTyping(file: PsiFile, offset: Int, typed: String) {
        WriteCommandAction.runWriteCommandAction(getProject()) {
            val document = document()
            document.insertString(offset, typed)
            PsiDocumentManager.getInstance(getProject()).commitDocument(document)
        }
        myFixture.getEditor().getCaretModel().moveToOffset(offset + typed.length)
        assertNotNull(file)
    }

    private fun charTyped(file: PsiFile, c: Char): TypedHandlerDelegate.Result {
        val result = arrayOfNulls<TypedHandlerDelegate.Result>(1)
        WriteCommandAction.runWriteCommandAction(getProject()) {
            result[0] = typedHandler.charTyped(c, getProject(), myFixture.getEditor(), file)
            PsiDocumentManager.getInstance(getProject()).commitDocument(document())
        }
        return result[0]!!
    }

    private fun document(): Document = myFixture.getEditor().getDocument()
}
