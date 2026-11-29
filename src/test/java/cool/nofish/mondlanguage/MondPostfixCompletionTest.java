package cool.nofish.mondlanguage;

import com.intellij.codeInsight.template.postfix.templates.PostfixTemplate;
import com.intellij.codeInsight.template.postfix.templates.StringBasedPostfixTemplate;
import com.intellij.openapi.util.JDOMUtil;
import com.intellij.psi.PsiErrorElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiFileFactory;
import com.intellij.psi.util.PsiTreeUtil;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import cool.nofish.mondlanguage.templates.MondPostfixTemplateProvider;
import org.jdom.Element;
import org.jetbrains.annotations.NotNull;
import org.junit.Test;

import java.io.InputStream;
import java.util.List;

public class MondPostfixCompletionTest extends LightPlatformCodeInsightFixture4TestCase {
    private final MondPostfixTemplateProvider provider = new MondPostfixTemplateProvider();

    @Test
    public void testProviderExposesThreeTemplates() {
        List<String> keys = provider.getTemplates().stream().map(PostfixTemplate::getKey).sorted().toList();
        assertEquals(List.of(".not", ".print", ".printLn"), keys);
    }

    @Test
    public void testTemplateStringsWrapExpression() {
        assertEquals("printLn($EXPR$)", templateString("printLn"));
        assertEquals("print($EXPR$)", templateString("print"));
        assertEquals("!($EXPR$)", templateString("not"));
    }

    @Test
    public void testApplicableAfterExpression() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE, "var value = count.printLn;\n");
        int dot = file.getText().indexOf(".printLn");

        assertTrue(template("printLn").isApplicable(file, myFixture.getEditor().getDocument(), dot));
        assertTrue(template("printLn").isApplicable(file, myFixture.getEditor().getDocument(), dot + 8));
    }

    @Test
    public void testNotApplicableInsideComment() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE, "// count.printLn\n");
        int dot = file.getText().indexOf(".printLn");

        assertFalse(template("printLn").isApplicable(file, myFixture.getEditor().getDocument(), dot));
    }

    @Test
    public void testNotApplicableInsideString() {
        PsiFile file = myFixture.configureByText(MondFileType.INSTANCE, "var text = \"count.printLn\";\n");
        int dot = file.getText().indexOf(".printLn");

        assertFalse(template("printLn").isApplicable(file, myFixture.getEditor().getDocument(), dot));
    }

    @Test
    public void testLiveTemplateSnippetsParseWithoutErrors() throws Exception {
        Element root = loadLiveTemplates();
        for (Element template : root.getChildren("template")) {
            String text = template.getAttributeValue("value");
            for (Element variable : template.getChildren("variable")) {
                text = text.replace("$" + variable.getAttributeValue("name") + "$",
                        variable.getAttributeValue("defaultValue", ""));
            }
            text = text.replace("$END$", "");
            PsiFile file = PsiFileFactory.getInstance(getProject())
                    .createFileFromText(template.getAttributeValue("name") + ".mnd", MondFileType.INSTANCE, text);
            PsiErrorElement error = PsiTreeUtil.findChildOfType(file, PsiErrorElement.class);
            assertNull(template.getAttributeValue("name") + " -> " + text
                    + " -> " + (error == null ? "" : error.getErrorDescription()), error);
        }
    }

    private @NotNull Element loadLiveTemplates() throws Exception {
        try (InputStream stream = getClass().getResourceAsStream("/liveTemplates/Mond.xml")) {
            assertNotNull(stream);
            return JDOMUtil.load(stream);
        }
    }

    private PostfixTemplate template(@NotNull String key) {
        return provider.getTemplates().stream()
                .filter(candidate -> ("." + key).equals(candidate.getKey()))
                .findFirst()
                .orElseThrow(() -> new AssertionError("missing template " + key));
    }

    private String templateString(@NotNull String key) {
        PostfixTemplate template = template(key);
        assertTrue(template instanceof StringBasedPostfixTemplate);
        PsiFile file = PsiFileFactory.getInstance(getProject())
                .createFileFromText("Template.mnd", MondFileType.INSTANCE, "");
        return ((StringBasedPostfixTemplate) template).getTemplateString(file);
    }
}
