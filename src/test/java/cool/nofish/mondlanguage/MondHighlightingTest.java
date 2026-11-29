package cool.nofish.mondlanguage;

import com.intellij.lexer.Lexer;
import com.intellij.psi.tree.IElementType;
import cool.nofish.mondlanguage.psi.MondTypes;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.junit.Test;

public class MondHighlightingTest extends LightPlatformCodeInsightFixture4TestCase {
    @Test
    public void testTokenization() {
        Lexer lexer = new MondLexerAdapter();
        lexer.start("var count = 10; // note");
        assertEquals(MondTypes.VAR, lexer.getTokenType());
        lexer.advance();
        while (lexer.getTokenType() != null && lexer.getTokenType() != MondTypes.NUMBER) {
            lexer.advance();
        }
        assertEquals(MondTypes.NUMBER, lexer.getTokenType());
        IElementType comment = null;
        while (lexer.getTokenType() != null) {
            if (lexer.getTokenType() == MondTypes.LINE_COMMENT) {
                comment = lexer.getTokenType();
                break;
            }
            lexer.advance();
        }
        assertEquals(MondTypes.LINE_COMMENT, comment);
    }

    @Test
    public void testNoSpuriousErrors() {
        myFixture.configureByText(MondFileType.INSTANCE,
                "var a = 1; // comment\nconst b = \"text\";\nfun f(x) -> x + 1;\n");
        myFixture.testHighlighting(false, false, false);
    }
}
