package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiErrorElement;
import com.intellij.psi.PsiFile;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.jetbrains.annotations.NotNull;
import org.junit.Test;

import java.util.ArrayList;
import java.util.List;

public class MondParsingTest extends LightPlatformCodeInsightFixture4TestCase {
    @Override
    protected String getTestDataPath() {
        return "src/test/testData";
    }

    @Test
    public void testComprehensiveSample() {
        PsiFile file = myFixture.configureByFiles("parser/sample.mnd", "parser/Util.mnd",
                "parser/Constants.mnd")[0];
        assertNotNull(file);
        List<PsiErrorElement> errors = errorElements(file);
        String detail = errors.stream().map(error -> error.getTextRange() + " " + error.getErrorDescription())
                .reduce((a, b) -> a + "; " + b).orElse("");
        assertTrue("Mond sample must parse without error elements: " + errors + " at " + detail, errors.isEmpty());

        List<MondDiagnostics.Diagnostic> diagnostics = MondFileAnalysis.diagnostics(file);
        assertTrue("Mond sample must be semantically clean: " + diagnostics, diagnostics.isEmpty());
    }

    private static List<PsiErrorElement> errorElements(@NotNull PsiElement element) {
        List<PsiErrorElement> result = new ArrayList<>();
        if (element instanceof PsiErrorElement error) result.add(error);
        for (PsiElement child : element.getChildren()) result.addAll(errorElements(child));
        return result;
    }
}
