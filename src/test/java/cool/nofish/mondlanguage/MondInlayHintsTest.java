package cool.nofish.mondlanguage;

import com.intellij.codeInsight.hints.InlayInfo;
import com.intellij.psi.PsiFile;
import com.intellij.psi.util.PsiTreeUtil;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import cool.nofish.mondlanguage.hints.MondInlayHintComputer;
import cool.nofish.mondlanguage.hints.MondParameterHintsProvider;
import cool.nofish.mondlanguage.psi.MondArgumentList;
import org.junit.Test;

import java.util.List;

public class MondInlayHintsTest extends LightPlatformCodeInsightFixture4TestCase {

    @Test
    public void testParameterNamesAreShownForSimpleCall() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE,
                "fun move(point, distance) -> point;\nvar next = move(origin, 2);\n");

        List<String> texts = texts(MondInlayHintComputer.parameterHints(file));
        assertEquals(List.of("point:", "distance:"), texts);
    }

    @Test
    public void testNoHintsWhenArgumentRepeatsParameterName() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE,
                "fun apply(value) -> value;\nvar result = apply(value);\n");

        assertTrue(MondInlayHintComputer.parameterHints(file).isEmpty());
    }

    @Test
    public void testNoHintsWhenArgumentsExceedParameters() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE,
                "fun one(a) -> a;\nvar result = one(1, 2);\n");

        assertTrue(MondInlayHintComputer.parameterHints(file).isEmpty());
    }

    @Test
    public void testNoHintsForMethodCall() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE,
                "fun twice(a) -> a * 2;\nvar result = target.twice(3);\n");

        assertTrue(MondInlayHintComputer.parameterHints(file).isEmpty());
    }

    @Test
    public void testLiteralKinds() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE,
                "var count = 3;\n"
                        + "var label = \"mond\";\n"
                        + "var flag = true;\n"
                        + "var nothing = null;\n"
                        + "var list = [1, 2];\n"
                        + "var map = { retries: 3 };\n"
                        + "var fn = fun (x) -> x;\n");

        List<String> texts = texts(MondInlayHintComputer.literalKindHints(file));
        assertEquals(List.of(": number", ": string", ": bool", ": null", ": array", ": object", ": function"),
                texts);
    }

    @Test
    public void testNoLiteralKindForNonLiteralExpression() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE,
                "var total = 1 + 2;\nvar shadow = total;\n");

        assertTrue(MondInlayHintComputer.literalKindHints(file).isEmpty());
    }

    @Test
    public void testParameterHintsProviderReusesComputation() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE,
                "fun move(point, distance) -> point;\nvar next = move(origin, 2);\n");
        MondArgumentList argumentList = PsiTreeUtil.findChildOfType(file, MondArgumentList.class);
        assertNotNull(argumentList);

        List<InlayInfo> hints = new MondParameterHintsProvider().getParameterHints(argumentList);
        assertEquals(2, hints.size());
        assertEquals("point:", hints.get(0).getText());
    }

    private static List<String> texts(List<MondInlayHintComputer.HintData> hints) {
        return hints.stream().map(MondInlayHintComputer.HintData::text).toList();
    }
}
