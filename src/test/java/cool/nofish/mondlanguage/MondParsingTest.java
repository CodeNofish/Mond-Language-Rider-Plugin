package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiErrorElement;
import com.intellij.psi.PsiFile;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixtureTestCase;
import org.jetbrains.annotations.NotNull;

public class MondParsingTest extends LightPlatformCodeInsightFixtureTestCase {
    @Override
    protected String getTestDataPath() {
        return "src/test/testData";
    }

    public void testComprehensiveSample() {
        PsiFile file = myFixture.configureByFile("parser/sample.mnd");
        assertNotNull(file);
        assertFalse("Mond sample must parse without error elements", containsErrorElement(file));
    }

    private static boolean containsErrorElement(@NotNull PsiElement element) {
        if (element instanceof PsiErrorElement) return true;
        for (PsiElement child : element.getChildren()) {
            if (containsErrorElement(child)) return true;
        }
        return false;
    }
}
