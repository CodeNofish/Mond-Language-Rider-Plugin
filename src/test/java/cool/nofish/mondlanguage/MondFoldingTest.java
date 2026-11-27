package cool.nofish.mondlanguage;

import com.intellij.lang.folding.FoldingDescriptor;
import com.intellij.psi.PsiFile;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixtureTestCase;

import java.util.List;

public class MondFoldingTest extends LightPlatformCodeInsightFixtureTestCase {
    public void testBlockAndCommentFolding() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE,
                "fun f() {\n  var a = [1,\n 2];\n}\n/* first\n second */\n");
        List<FoldingDescriptor> descriptors = new MondFoldingBuilder()
                .buildFoldRegions(file, file.getViewProvider().getDocument(), false);
        assertFalse(descriptors.isEmpty());
    }
}
