package cool.nofish.mondlanguage

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Test

class MondAnnotationTest : LightPlatformCodeInsightFixture4TestCase() {
    @Test
    fun testSemanticDiagnostics() {
        myFixture.configureByText(
            "Diagnostics.mnd",
            "var used = 1;\n" +
                "const fixed = 2;\n" +
                "fun check(value, <warning descr=\"Duplicate parameter: 'value'\">value</warning>) {\n" +
                "    print(value);\n" +
                "    <error descr=\"Cannot assign to const 'fixed'\">fixed</error> = 3;\n" +
                "    <error descr=\"Undefined variable: 'missingSymbol'\">missingSymbol</error>;\n" +
                "}\n" +
                "print(used);\n"
        )
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true)
    }

    @Test
    fun testSameParameterNameInDifferentFunctionsIsValid() {
        myFixture.configureByText(
            "DuplicateScopes.mnd",
            "fun first(value) { print(value); }\n" +
                "fun second(value) { print(value); }\n"
        )
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true)
    }

    @Test
    fun testMissingModuleWarning() {
        myFixture.configureByText(
            "MissingModule.mnd",
            "import <warning descr=\"Module 'Missing' not found\">Missing</warning>;\n"
        )
        // 语义高亮以 INFORMATION 级标记实现，info 断言由 MondSemanticHighlightingTest 覆盖
        myFixture.testHighlighting(true, false, true)
    }
}
