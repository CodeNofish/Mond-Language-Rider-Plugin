package cool.nofish.mondlanguage

import com.intellij.codeInsight.hints.InlayInfo
import com.intellij.psi.PsiFile
import com.intellij.psi.util.PsiTreeUtil
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.hints.MondInlayHintComputer
import cool.nofish.mondlanguage.hints.MondParameterHintsProvider
import cool.nofish.mondlanguage.psi.MondArgumentList
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondInlayHintsTest : LightPlatformCodeInsightFixture4TestCase() {

    @Test
    fun testParameterNamesAreShownForSimpleCall() {
        val file = myFixture.configureByText(
            MondFileType.INSTANCE,
            "fun move(point, distance) -> point;\nvar next = move(origin, 2);\n"
        )

        val texts = texts(MondInlayHintComputer.parameterHints(file))
        assertEquals(listOf("point:", "distance:"), texts)
    }

    @Test
    fun testNoHintsWhenArgumentRepeatsParameterName() {
        val file = myFixture.configureByText(
            MondFileType.INSTANCE,
            "fun apply(value) -> value;\nvar result = apply(value);\n"
        )

        assertTrue(MondInlayHintComputer.parameterHints(file).isEmpty())
    }

    @Test
    fun testNoHintsWhenArgumentsExceedParameters() {
        val file = myFixture.configureByText(
            MondFileType.INSTANCE,
            "fun one(a) -> a;\nvar result = one(1, 2);\n"
        )

        assertTrue(MondInlayHintComputer.parameterHints(file).isEmpty())
    }

    @Test
    fun testNoHintsForMethodCall() {
        val file = myFixture.configureByText(
            MondFileType.INSTANCE,
            "fun twice(a) -> a * 2;\nvar result = target.twice(3);\n"
        )

        assertTrue(MondInlayHintComputer.parameterHints(file).isEmpty())
    }

    @Test
    fun testLiteralKinds() {
        val file = myFixture.configureByText(
            MondFileType.INSTANCE,
            "var count = 3;\n" +
                "var label = \"mond\";\n" +
                "var flag = true;\n" +
                "var nothing = null;\n" +
                "var list = [1, 2];\n" +
                "var map = { retries: 3 };\n" +
                "var fn = fun (x) -> x;\n"
        )

        val texts = texts(MondInlayHintComputer.literalKindHints(file))
        assertEquals(
            listOf(": number", ": string", ": bool", ": null", ": array", ": object", ": function"),
            texts
        )
    }

    @Test
    fun testNoLiteralKindForNonLiteralExpression() {
        val file = myFixture.configureByText(
            MondFileType.INSTANCE,
            "var total = 1 + 2;\nvar shadow = total;\n"
        )

        assertTrue(MondInlayHintComputer.literalKindHints(file).isEmpty())
    }

    @Test
    fun testParameterHintsProviderReusesComputation() {
        val file = myFixture.configureByText(
            MondFileType.INSTANCE,
            "fun move(point, distance) -> point;\nvar next = move(origin, 2);\n"
        )
        val argumentList = PsiTreeUtil.findChildOfType(file, MondArgumentList::class.java)
        assertNotNull(argumentList)

        val hints = MondParameterHintsProvider().getParameterHints(argumentList!!)
        assertEquals(2, hints.size)
        assertEquals("point:", hints[0].text)
    }

    private fun texts(hints: List<MondInlayHintComputer.HintData>): List<String> =
        hints.map { it.text() }
}
