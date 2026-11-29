package cool.nofish.mondlanguage;

import com.intellij.openapi.command.WriteCommandAction;
import com.intellij.openapi.editor.Document;
import com.intellij.psi.PsiDocumentManager;
import com.intellij.psi.PsiFile;
import com.intellij.psi.util.PsiTreeUtil;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import cool.nofish.mondlanguage.editor.MondBraceMatcher;
import cool.nofish.mondlanguage.editor.MondTypedHandler;
import cool.nofish.mondlanguage.psi.MondBlock;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.junit.Test;

public class MondEditorBehaviorTest extends LightPlatformCodeInsightFixture4TestCase {

    private final MondTypedHandler typedHandler = new MondTypedHandler();

    @Test
    public void testBraceMatcherPairsAllBrackets() {
        MondBraceMatcher matcher = new MondBraceMatcher();
        assertEquals(3, matcher.getPairs().length);
        assertTrue(matcher.isPairedBracesAllowedBeforeType(MondTypes.LBRACE, MondTypes.SEMICOLON));
        assertTrue(matcher.isPairedBracesAllowedBeforeType(MondTypes.LPAREN, MondTypes.COMMA));
        assertFalse(matcher.isPairedBracesAllowedBeforeType(MondTypes.LBRACE, MondTypes.IDENTIFIER));
    }

    @Test
    public void testBraceMatcherFindsBlockStart() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE, "fun demo() {\n    printLn(1);\n}\n");
        int brace = file.getText().indexOf('{');
        MondBlock block = PsiTreeUtil.findChildOfType(file, MondBlock.class);
        assertNotNull(block);
        assertEquals(block.getTextRange().getStartOffset(), new MondBraceMatcher().getCodeConstructStart(file, brace));
    }

    @Test
    public void testTypedHandlerClosesStringLiteral() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE, "var greeting = ;\n");
        simulateTyping(file, file.getText().indexOf(';'), "\"");

        assertEquals(MondTypedHandler.Result.STOP, charTyped(file, '"'));
        assertEquals("var greeting = \"\";\n", document().getText());
    }

    @Test
    public void testTypedHandlerDoesNotNestQuotes() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE, "var greeting = ;\n");
        simulateTyping(file, file.getText().indexOf(';'), "\"\"");

        assertEquals(MondTypedHandler.Result.CONTINUE, charTyped(file, '"'));
        assertEquals("var greeting = \"\";\n", document().getText());
    }

    @Test
    public void testTypedHandlerSkipsExistingClosingBrace() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE, "fun demo() {}\n");
        simulateTyping(file, file.getText().indexOf('}'), "}");

        assertEquals(MondTypedHandler.Result.STOP, charTyped(file, '}'));
        assertEquals("fun demo() {}\n", document().getText());
    }

    @Test
    public void testTypedHandlerSkipsExistingClosingParenthesis() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE, "printLn();\n");
        simulateTyping(file, file.getText().indexOf(')'), ")");

        assertEquals(MondTypedHandler.Result.STOP, charTyped(file, ')'));
        assertEquals("printLn();\n", document().getText());
    }

    private void simulateTyping(PsiFile file, int offset, String typed) {
        WriteCommandAction.runWriteCommandAction(getProject(), () -> {
            Document document = document();
            document.insertString(offset, typed);
            PsiDocumentManager.getInstance(getProject()).commitDocument(document);
        });
        myFixture.getEditor().getCaretModel().moveToOffset(offset + typed.length());
        assertNotNull(file);
    }

    private MondTypedHandler.Result charTyped(PsiFile file, char c) {
        MondTypedHandler.Result[] result = new MondTypedHandler.Result[1];
        WriteCommandAction.runWriteCommandAction(getProject(), () -> {
            result[0] = typedHandler.charTyped(c, getProject(), myFixture.getEditor(), file);
            PsiDocumentManager.getInstance(getProject()).commitDocument(document());
        });
        return result[0];
    }

    private Document document() {
        return myFixture.getEditor().getDocument();
    }
}
