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
}
