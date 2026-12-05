package cool.nofish.mondlanguage

import com.intellij.psi.PsiElement
import com.intellij.psi.util.PsiTreeUtil
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.psi.MondTypes
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Test

class MondOfficialSemanticsTest : LightPlatformCodeInsightFixture4TestCase() {
    override fun tearDown() {
        val settings = MondProjectSettings.getInstance(getProject())
        settings.setUseImplicitGlobals(false)
        settings.setMakeRootDeclarationsGlobal(false)
        settings.setProvidedGlobals(emptyList<String>())
        settings.setSearchBesideScript(true)
        settings.setSearchDirectories(listOf("."))
        super.tearDown()
    }

    @Test
    fun testDeclarationIsNotVisibleBeforeItsSourcePosition() {
        myFixture.configureByText("Order.mnd",
            "var a = 1;\n" +
            "print(a);\n" +
            "<error descr=\"Undefined variable: 'later'\">later</error>;\n" +
            "var later = 2;\n" +
            "print(later);\n")
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true)
    }

    @Test
    fun testCaseClauseScopeIsIsolated() {
        myFixture.configureByText("CaseScope.mnd",
            "switch (1) { case 1: var hidden = 1; print(hidden); }\n" +
            "<error descr=\"Undefined variable: 'hidden'\">hidden</error>;\n")
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true)
    }

    @Test
    fun testDestructuringAliasIsTheOnlyLocalBinding() {
        myFixture.configureByText("Destructure.mnd",
            "var obj = {};\n" +
            "const { a: b } = obj;\n" +
            "print(b);\n")
        var aliasUse: PsiElement? = null
        for (element in PsiTreeUtil.findChildrenOfType(myFixture.getFile(), PsiElement::class.java)) {
            if (element.getNode() != null && element.getNode().getElementType() === MondTypes.IDENTIFIER
                && "b" == element.getText()) {
                aliasUse = element
            }
        }
        assertNotNull(aliasUse)
        assertFalse(MondScopeResolver.resolve(aliasUse!!, "b").isEmpty())
    }

    @Test
    fun testGlobalDeclarationIsReadonly() {
        myFixture.configureByText("Global.mnd",
            "__declare_globals shared;\n" +
            "<error descr=\"Cannot modify 'shared' because it is readonly\">shared</error> = 1;\n" +
            "print(shared);\n")
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true)
    }

    @Test
    fun testImplicitGlobalsConfigurationSuppressesUndefinedVariable() {
        MondProjectSettings.getInstance(getProject()).setUseImplicitGlobals(true)
        myFixture.configureByText("Implicit.mnd", "print(missing);\n")
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true)
    }

    @Test
    fun testProvidedGlobalIsVisible() {
        MondProjectSettings.getInstance(getProject()).setProvidedGlobals(listOf("CustomHost"))
        myFixture.configureByText("Provided.mnd", "print(CustomHost);\n")
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true)
    }

    @Test
    fun testUdoArityDiagnostic() {
        myFixture.configureByText("Udo.mnd",
            "<warning descr=\"An operator must take exactly one or two parameters\">fun ($) () -> 1</warning>;\n")
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true)
    }

    @Test
    fun testBreakOutsideLoopDiagnostic() {
        myFixture.configureByText("Jump.mnd",
            "<warning descr=\"'break' outside of a loop or switch\">break</warning>;\n")
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true)
    }

    @Test
    fun testExportMustBeConstFunOrSeq() {
        myFixture.configureByText("Export.mnd",
            "<warning descr=\"Only top-level const, fun and seq declarations can be exported\">export fun ($) (a) -> a</warning>;\n")
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true)
    }

    private fun elementAtCaret(): PsiElement {
        val element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset())
        assertNotNull(element)
        return element!!
    }
}
