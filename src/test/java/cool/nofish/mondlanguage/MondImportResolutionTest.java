package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import cool.nofish.mondlanguage.psi.MondConstBinding;
import cool.nofish.mondlanguage.psi.MondFunctionDeclaration;
import org.junit.Test;

import java.util.List;

public class MondImportResolutionTest extends LightPlatformCodeInsightFixture4TestCase {
    @Test
    public void testQualifiedExportResolution() {
        myFixture.addFileToProject("Util.mnd", "export fun clamp(v, min, max) -> v;\n");
        myFixture.configureByText("Main.mnd",
                "import Util;\nvar result = Util.cl<caret>amp(1, 2, 3);\n");

        PsiElement target = MondReference.qualified(elementAtCaret(), "clamp").resolve();
        assertNotNull(target);
        assertInstanceOf(target, MondFunctionDeclaration.class);
        assertEquals("Util.mnd", target.getContainingFile().getName());
    }

    @Test
    public void testFromImportAliasResolution() {
        myFixture.addFileToProject("Constants.mnd", "export const pi = 3;\n");
        myFixture.configureByText("Main.mnd",
                "from Constants import { pi: p };\nvar result = <caret>p;\n");

        List<MondSymbol> symbols = MondScopeResolver.resolve(elementAtCaret(), "p");
        assertFalse(symbols.isEmpty());
        PsiElement target = symbols.get(0).navigationElement();
        assertNotNull(target);
        assertInstanceOf(target, MondConstBinding.class);
        assertEquals("Constants.mnd", target.getContainingFile().getName());
    }

    private PsiElement elementAtCaret() {
        PsiElement element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset());
        assertNotNull(element);
        return element;
    }
}
