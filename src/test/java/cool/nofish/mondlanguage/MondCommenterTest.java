package cool.nofish.mondlanguage;

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.junit.Test;

public class MondCommenterTest extends LightPlatformCodeInsightFixture4TestCase {
    @Test
    public void testCommenterConfiguration() {
        MondCommenter commenter = new MondCommenter();
        assertEquals("//", commenter.getLineCommentPrefix());
        assertEquals("/*", commenter.getBlockCommentPrefix());
        assertEquals("*/", commenter.getBlockCommentSuffix());
        assertNotNull(commenter.getLineCommentPrefix());
    }
}
