package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.junit.Test;

import java.util.List;

public class MondModuleResolutionTest extends LightPlatformCodeInsightFixture4TestCase {
    @Override
    protected void tearDown() throws Exception {
        MondProjectSettings settings = MondProjectSettings.getInstance(getProject());
        settings.setSearchDirectories(List.of("."));
        settings.setSearchBesideScript(true);
        super.tearDown();
    }

    @Test
    public void testScriptDirectoryIsSearchedFirstForMnd() {
        myFixture.addFileToProject("Util.mnd", "export fun clamp(v) -> v;\n");
        myFixture.configureByText("Main.mnd", "import Uti<caret>l;\n");

        List<PsiFile> files = MondModuleIndex.resolveModule(elementAtCaret(), "Util");
        assertFalse(files.isEmpty());
        assertEquals("Util.mnd", files.get(0).getName());
    }

    @Test
    public void testMondExtensionIsStillSupported() {
        myFixture.addFileToProject("Util.mond", "export fun clamp(v) -> v;\n");
        myFixture.configureByText("Main.mnd", "import \"Util.<caret>mond\";\n");

        List<PsiFile> files = MondModuleIndex.resolveModule(elementAtCaret(), "Util.mond");
        assertFalse(files.isEmpty());
        assertEquals("Util.mond", files.get(0).getName());
    }

    @Test
    public void testModulesInUnconfiguredSubdirectoriesAreNotFound() {
        myFixture.addFileToProject("nested/Util.mnd", "export fun clamp(v) -> v;\n");
        myFixture.configureByText("Main.mnd", "import Uti<caret>l;\n");

        assertTrue(MondModuleIndex.resolveModule(elementAtCaret(), "Util").isEmpty());
    }

    @Test
    public void testImportBindingNameValidation() {
        assertTrue(MondModuleIndex.isValidBoundName("Util"));
        assertTrue(MondModuleIndex.isValidBoundName("Util_2"));
        assertFalse(MondModuleIndex.isValidBoundName("_Util"));
        assertFalse(MondModuleIndex.isValidBoundName("util"));
        assertFalse(MondModuleIndex.isValidBoundName("My-Util"));
    }

    private PsiElement elementAtCaret() {
        PsiElement element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset());
        assertNotNull(element);
        return element;
    }
}
