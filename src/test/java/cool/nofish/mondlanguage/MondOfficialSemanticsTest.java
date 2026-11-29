package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.junit.Test;

public class MondOfficialSemanticsTest extends LightPlatformCodeInsightFixture4TestCase {
    @Override
    protected void tearDown() throws Exception {
        MondProjectSettings settings = MondProjectSettings.getInstance(getProject());
        settings.setUseImplicitGlobals(false);
        settings.setMakeRootDeclarationsGlobal(false);
        settings.setProvidedGlobals(java.util.List.of());
        settings.setSearchBesideScript(true);
        settings.setSearchDirectories(java.util.List.of("."));
        super.tearDown();
    }

    @Test
    public void testDeclarationIsNotVisibleBeforeItsSourcePosition() {
        myFixture.configureByText("Order.mnd",
                "var a = 1;\n" +
                "print(a);\n" +
                "<error descr=\"Undefined variable: 'later'\">later</error>;\n" +
                "var later = 2;\n" +
                "print(later);\n");
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true);
    }

    @Test
    public void testCaseClauseScopeIsIsolated() {
        myFixture.configureByText("CaseScope.mnd",
                "switch (1) { case 1: var hidden = 1; print(hidden); }\n" +
                "<error descr=\"Undefined variable: 'hidden'\">hidden</error>;\n");
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true);
    }

    @Test
    public void testDestructuringAliasIsTheOnlyLocalBinding() {
        myFixture.configureByText("Destructure.mnd",
                "var obj = {};\n" +
                "const { a: b } = obj;\n" +
                "print(b);\n");
        PsiElement aliasUse = null;
        for (PsiElement element : com.intellij.psi.util.PsiTreeUtil.findChildrenOfType(
                myFixture.getFile(), PsiElement.class)) {
            if (element.getNode() != null && element.getNode().getElementType()
                    == cool.nofish.mondlanguage.psi.MondTypes.IDENTIFIER && "b".equals(element.getText())) {
                aliasUse = element;
            }
        }
        assertNotNull(aliasUse);
        assertFalse(MondScopeResolver.resolve(aliasUse, "b").isEmpty());
    }

    @Test
    public void testGlobalDeclarationIsReadonly() {
        myFixture.configureByText("Global.mnd",
                "__declare_globals shared;\n" +
                "<error descr=\"Cannot modify 'shared' because it is readonly\">shared</error> = 1;\n" +
                "print(shared);\n");
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true);
    }

    @Test
    public void testImplicitGlobalsConfigurationSuppressesUndefinedVariable() {
        MondProjectSettings.getInstance(getProject()).setUseImplicitGlobals(true);
        myFixture.configureByText("Implicit.mnd", "print(missing);\n");
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true);
    }

    @Test
    public void testProvidedGlobalIsVisible() {
        MondProjectSettings.getInstance(getProject()).setProvidedGlobals(java.util.List.of("CustomHost"));
        myFixture.configureByText("Provided.mnd", "print(CustomHost);\n");
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true);
    }

    @Test
    public void testUdoArityDiagnostic() {
        myFixture.configureByText("Udo.mnd",
                "<warning descr=\"An operator must take exactly one or two parameters\">fun ($) () -> 1</warning>;\n");
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true);
    }

    @Test
    public void testBreakOutsideLoopDiagnostic() {
        myFixture.configureByText("Jump.mnd",
                "<warning descr=\"'break' outside of a loop or switch\">break</warning>;\n");
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true);
    }

    @Test
    public void testExportMustBeConstFunOrSeq() {
        myFixture.configureByText("Export.mnd",
                "<warning descr=\"Only top-level const, fun and seq declarations can be exported\">export fun ($) (a) -> a</warning>;\n");
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true);
    }

    private PsiElement elementAtCaret() {
        PsiElement element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset());
        assertNotNull(element);
        return element;
    }
}
