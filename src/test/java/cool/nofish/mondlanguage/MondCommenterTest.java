package cool.nofish.mondlanguage;

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixtureTestCase;

public class MondCommenterTest extends LightPlatformCodeInsightFixtureTestCase {
    public void testCommenterConfiguration() {
        MondCommenter commenter = new MondCommenter();
        assertEquals("//", commenter.getLineCommentPrefix());
        assertEquals("/*", commenter.getBlockCommentPrefix());
        assertEquals("*/", commenter.getBlockCommentSuffix());
    }

    public void testToggleLineComment() {
        myFixture.configureByText(MondFileType.INSTANCE, "var a = 1;<caret>");
        myFixture.performEditorAction("CommentByLineComment");
        assertEquals("//var a = 1;", myFixture.getFile().getText());
    }
}
