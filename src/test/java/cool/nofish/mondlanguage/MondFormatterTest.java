package cool.nofish.mondlanguage;

import com.intellij.openapi.command.WriteCommandAction;
import com.intellij.openapi.util.Computable;
import com.intellij.psi.PsiFile;
import com.intellij.psi.codeStyle.CodeStyleManager;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.junit.Test;

public class MondFormatterTest extends LightPlatformCodeInsightFixture4TestCase {

    private String reformat(String text) {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE, text);
        WriteCommandAction.runWriteCommandAction(getProject(),
                (Computable<Object>) () -> {
                    CodeStyleManager.getInstance(getProject()).reformat(file);
                    return null;
                });
        return file.getText();
    }

    @Test
    public void testBlockIsExpandedAndIndented() {
        String formatted = reformat("fun f(){var a=1;return a;}");
        assertEquals("fun f() {\n    var a = 1;\n    return a;\n}", formatted);
    }

    @Test
    public void testSpacingOfOperatorsAndCalls() {
        String formatted = reformat("var x=1+2*3;\nvar y=f(x, 4);\n");
        assertTrue(formatted, formatted.contains("var x = 1 + 2 * 3;"));
        assertTrue(formatted, formatted.contains("var y = f(x, 4);"));
    }

    @Test
    public void testArrowBodyIsNotExpanded() {
        String formatted = reformat("fun twice(x)->x*2;");
        assertEquals("fun twice(x) -> x * 2;", formatted);
    }

    @Test
    public void testFormattingIsIdempotent() {
        String once = reformat("if(x){printLn(\"a\");}else{printLn(\"b\");}");
        String twice = reformat(once);
        assertEquals(once, twice);
    }

    @Test
    public void testObjectLiteralSpacing() {
        String formatted = reformat("var config={retries:3,timeout:1000};");
        assertTrue(formatted, formatted.contains("{ retries: 3, timeout: 1000 }"));
    }
}
