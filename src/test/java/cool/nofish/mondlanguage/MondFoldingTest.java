package cool.nofish.mondlanguage;

import com.intellij.lang.folding.FoldingDescriptor;
import com.intellij.psi.PsiFile;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.junit.Test;

public class MondFoldingTest extends LightPlatformCodeInsightFixture4TestCase {
    @Test
    public void testBlockAndCommentFolding() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE,
                "fun f() {\n  var a = [1,\n 2];\n}\n/* first\n second */\n");
        FoldingDescriptor[] descriptors = new MondFoldingBuilder()
                .buildFoldRegions(file, file.getViewProvider().getDocument(), false);
        assertFalse(descriptors.length == 0);
    }
}
