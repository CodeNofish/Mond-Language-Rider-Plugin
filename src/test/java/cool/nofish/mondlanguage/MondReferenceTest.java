package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.junit.Test;

public class MondReferenceTest extends LightPlatformCodeInsightFixture4TestCase {
    @Test
    public void testModuleReferenceResolvesAcrossFiles() {
        myFixture.addFileToProject("Util.mnd", "export fun clamp(v) -> v;\n");
        myFixture.configureByText("Main.mnd", "import Ut<caret>il;\n");

        PsiElement target = MondReference.module(elementAtCaret(), "Util").resolve();
        assertNotNull(target);
        assertInstanceOf(target, PsiFile.class);
        assertEquals("Util.mnd", target.getContainingFile().getName());
    }

    @Test
    public void testModuleReferenceRenameUpdatesImport() {
        myFixture.addFileToProject("Util.mnd", "export fun clamp(v) -> v;\n");
        myFixture.configureByText("Main.mnd", "import Ut<caret>il;\n");

        com.intellij.openapi.command.WriteCommandAction.runWriteCommandAction(getProject(),
                (com.intellij.openapi.util.Computable<Void>) () -> {
                    MondReference.module(elementAtCaret(), "Util").handleElementRename("Common");
                    return null;
                });

        assertTrue(myFixture.getFile().getText().contains("import Common;"));
    }

    private PsiElement elementAtCaret() {
        PsiElement element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset());
        assertNotNull(element);
        return element;
    }
}
