package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import com.intellij.psi.util.PsiTreeUtil;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import cool.nofish.mondlanguage.psi.MondFunctionDeclaration;
import org.junit.Test;

import java.util.List;

public class MondScopeResolutionTest extends LightPlatformCodeInsightFixture4TestCase {
    @Test
    public void testBlockScopeShadowsOuterDeclaration() {
        myFixture.configureByText("Scope.mnd",
                "var value = 1;\nfun demo() { var value = 2; val<caret>ue; }\n");

        List<MondSymbol> symbols = MondScopeResolver.resolve(elementAtCaret(), "value");
        assertFalse(symbols.isEmpty());
        PsiElement target = symbols.get(0).declaration();
        assertNotNull(target);
        assertNotNull(PsiTreeUtil.getParentOfType(target, MondFunctionDeclaration.class));
    }

    @Test
    public void testOuterScopeIsVisibleAfterBlock() {
        myFixture.configureByText("Scope.mnd",
                "var outer = 1;\nfun demo() { { var inner = 2; } out<caret>er; }\n");

        List<MondSymbol> symbols = MondScopeResolver.resolve(elementAtCaret(), "outer");
        assertFalse(symbols.isEmpty());
        PsiElement target = symbols.get(0).declaration();
        assertNotNull(target);
        assertNull(PsiTreeUtil.getParentOfType(target, MondFunctionDeclaration.class));
    }

    @Test
    public void testInnerScopeIsNotVisibleOutsideBlock() {
        myFixture.configureByText("Scope.mnd",
                "fun demo() { { var inner = 2; } inn<caret>er; }\n");

        assertTrue(MondScopeResolver.resolve(elementAtCaret(), "inner").isEmpty());
    }

    private PsiElement elementAtCaret() {
        PsiElement element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset());
        assertNotNull(element);
        return element;
    }
}
