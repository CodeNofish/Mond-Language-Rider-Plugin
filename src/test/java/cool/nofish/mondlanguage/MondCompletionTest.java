package cool.nofish.mondlanguage;

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.junit.Test;

import java.util.List;

public class MondCompletionTest extends LightPlatformCodeInsightFixture4TestCase {
    @Test
    public void testKeywordAndLocalSymbolCompletion() {
        myFixture.configureByText(MondFileType.INSTANCE,
                "var alpha = 1;\nfun test() { <caret> }\n");
        myFixture.completeBasic();
        List<String> lookupStrings = myFixture.getLookupElementStrings();
        assertNotNull(lookupStrings);
        assertTrue(lookupStrings.contains("alpha"));
        assertTrue(lookupStrings.contains("foreach"));
        assertTrue(lookupStrings.contains("print"));
    }

    @Test
    public void testDecoratorOnlyListsCallables() {
        myFixture.configureByText(MondFileType.INSTANCE, """
                fun wrap(f) { return f; }
                fun write(f) { return f; }
                var value = 1;
                @wr<caret>
                var target = 1;
                """);
        myFixture.completeBasic();
        List<String> lookupStrings = myFixture.getLookupElementStrings();
        assertNotNull(lookupStrings);
        assertTrue(lookupStrings.toString(), lookupStrings.contains("wrap"));
        assertFalse(lookupStrings.toString(), lookupStrings.contains("foreach"));
        assertFalse(lookupStrings.toString(), lookupStrings.contains("value"));
    }

    @Test
    public void testCallArgumentKeepsConstantsAndVariables() {
        myFixture.configureByText(MondFileType.INSTANCE, """
                var callback = 1;
                print(<caret>);
                """);
        myFixture.completeBasic();
        List<String> lookupStrings = myFixture.getLookupElementStrings();
        assertNotNull(lookupStrings);
        assertTrue(lookupStrings.toString(), lookupStrings.contains("callback"));
        assertTrue(lookupStrings.toString(), lookupStrings.contains("true"));
        assertFalse(lookupStrings.toString(), lookupStrings.contains("foreach"));
    }

    @Test
    public void testObjectKeyListsMetaMethods() {
        myFixture.configureByText(MondFileType.INSTANCE, "var o = { <caret> };\n");
        myFixture.completeBasic();
        List<String> lookupStrings = myFixture.getLookupElementStrings();
        assertNotNull(lookupStrings);
        assertTrue(lookupStrings.toString(), lookupStrings.contains("__add"));
        assertTrue(lookupStrings.toString(), lookupStrings.contains("__call"));
        assertFalse(lookupStrings.toString(), lookupStrings.contains("foreach"));
    }
}
