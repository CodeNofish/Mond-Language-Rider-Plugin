package cool.nofish.mondlanguage;

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import cool.nofish.mondlanguage.completion.MondImportInsertion;
import org.junit.Test;

import java.util.List;

public class MondAutoImportTest extends LightPlatformCodeInsightFixture4TestCase {
    @Override
    protected void tearDown() throws Exception {
        MondProjectSettings.getInstance(getProject()).setAutoImportEnabled(true);
        super.tearDown();
    }

    @Test
    public void testCrossModuleCandidateAppears() {
        myFixture.addFileToProject("Constants.mnd",
                "export fun greet() { return 1; }\nexport fun greeting() { return 2; }\n");
        myFixture.configureByText(MondFileType.INSTANCE, "var value = gre<caret>;\n");
        myFixture.completeBasic();

        List<String> strings = myFixture.getLookupElementStrings();
        assertNotNull(strings);
        assertEquals(strings.toString(), 1, strings.stream().filter("greet"::equals).count());
        assertTrue(strings.toString(), strings.contains("greeting"));
    }

    @Test
    public void testDisabledSwitchHidesCandidates() {
        MondProjectSettings.getInstance(getProject()).setAutoImportEnabled(false);
        myFixture.addFileToProject("Constants.mnd", "export fun greet() { return 1; }\n");
        myFixture.configureByText(MondFileType.INSTANCE, "var value = gre<caret>;\n");
        myFixture.completeBasic();

        List<String> strings = myFixture.getLookupElementStrings();
        assertTrue(strings == null || strings.stream().noneMatch("greet"::equals));
    }

    @Test
    public void testInsertAfterLastImport() {
        myFixture.addFileToProject("Constants.mnd", "export fun greet() { return 1; }\n");
        myFixture.configureByText(MondFileType.INSTANCE, "import Util;\n\nvar value = 1;\n");

        MondImportInsertion.insert(myFixture.getFile(), "greet", "Constants", null);

        String text = myFixture.getFile().getText();
        assertTrue(text, text.matches("(?s).*from Constants import \\{\\s*greet\\s*\\};.*"));
        assertTrue(text, text.indexOf("from Constants") > text.indexOf("import Util"));
    }

    @Test
    public void testExistingFromImportIsMerged() {
        myFixture.addFileToProject("Util.mnd",
                "export fun alpha() { return 1; }\nexport fun beta() { return 2; }\n");
        myFixture.configureByText(MondFileType.INSTANCE, "from Util import { alpha };\n\nvar value = 1;\n");

        MondImportInsertion.insert(myFixture.getFile(), "beta", "Util", null);

        String text = myFixture.getFile().getText();
        assertTrue(text, text.contains("alpha, beta"));
        assertEquals(1, text.split("from Util", -1).length - 1);
    }

    @Test
    public void testRepeatedInsertionIsIdempotent() {
        myFixture.addFileToProject("Constants.mnd", "export fun greet() { return 1; }\n");
        myFixture.configureByText(MondFileType.INSTANCE, "var value = 1;\n");

        MondImportInsertion.insert(myFixture.getFile(), "greet", "Constants", null);
        MondImportInsertion.insert(myFixture.getFile(), "greet", "Constants", null);

        String text = myFixture.getFile().getText();
        assertEquals(1, text.split("greet", -1).length - 1);
    }

    @Test
    public void testNoImportInsertedInsideMemberAccess() {
        myFixture.addFileToProject("Constants.mnd", "export fun greet() { return 1; }\n");
        myFixture.configureByText(MondFileType.INSTANCE, "var value = Math.<caret>\n");
        myFixture.completeBasic();

        List<String> strings = myFixture.getLookupElementStrings();
        assertNotNull(strings);
        assertTrue(strings.toString(), strings.contains("abs"));
        assertFalse(strings.toString(), strings.contains("greet"));
    }
}
