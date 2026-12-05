package cool.nofish.mondlanguage

import com.intellij.codeInsight.template.postfix.templates.PostfixTemplate
import com.intellij.codeInsight.template.postfix.templates.StringBasedPostfixTemplate
import com.intellij.openapi.util.JDOMUtil
import com.intellij.psi.PsiErrorElement
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiFileFactory
import com.intellij.psi.util.PsiTreeUtil
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.templates.MondPostfixTemplateProvider
import org.jdom.Element
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondPostfixCompletionTest : LightPlatformCodeInsightFixture4TestCase() {
    private val provider = MondPostfixTemplateProvider()

    @Test
    fun testProviderExposesThreeTemplates() {
        val keys = provider.getTemplates().stream().map { it.getKey() }.sorted().toList()
        assertEquals(listOf(".not", ".print", ".printLn"), keys)
    }

    @Test
    fun testTemplateStringsWrapExpression() {
        assertEquals("printLn(\$EXPR\$)", templateString("printLn"))
        assertEquals("print(\$EXPR\$)", templateString("print"))
        assertEquals("!(\$EXPR\$)", templateString("not"))
    }

    @Test
    fun testApplicableAfterExpression() {
        val file = myFixture.configureByText(MondFileType.INSTANCE, "var value = count.printLn;\n")
        val dot = file.getText().indexOf(".printLn")

        assertTrue(template("printLn").isApplicable(file, myFixture.getEditor().getDocument(), dot))
        assertTrue(template("printLn").isApplicable(file, myFixture.getEditor().getDocument(), dot + 8))
    }

    @Test
    fun testNotApplicableInsideComment() {
        val file = myFixture.configureByText(MondFileType.INSTANCE, "// count.printLn\n")
        val dot = file.getText().indexOf(".printLn")

        assertFalse(template("printLn").isApplicable(file, myFixture.getEditor().getDocument(), dot))
    }

    @Test
    fun testNotApplicableInsideString() {
        val file = myFixture.configureByText(MondFileType.INSTANCE, "var text = \"count.printLn\";\n")
        val dot = file.getText().indexOf(".printLn")

        assertFalse(template("printLn").isApplicable(file, myFixture.getEditor().getDocument(), dot))
    }

    @Test
    fun testLiveTemplateSnippetsParseWithoutErrors() {
        val root = loadLiveTemplates()
        for (template in root.getChildren("template")) {
            var text: String = template.getAttributeValue("value")
            for (variable in template.getChildren("variable")) {
                text = text.replace("\$" + variable.getAttributeValue("name") + "\$",
                    variable.getAttributeValue("defaultValue", ""))
            }
            text = text.replace("\$END\$", "")
            val file = PsiFileFactory.getInstance(getProject())
                .createFileFromText(template.getAttributeValue("name") + ".mnd", MondFileType.INSTANCE, text)
            val error = PsiTreeUtil.findChildOfType(file, PsiErrorElement::class.java)
            assertNull(template.getAttributeValue("name") + " -> " + text + " -> " +
                (if (error == null) "" else error.getErrorDescription()), error)
        }
    }

    private fun loadLiveTemplates(): Element {
        val stream = javaClass.getResourceAsStream("/liveTemplates/Mond.xml")
        assertNotNull(stream)
        return stream.use { JDOMUtil.load(it) }
    }

    private fun template(key: String): PostfixTemplate {
        return provider.getTemplates().stream()
            .filter { candidate -> "." + key == candidate.getKey() }
            .findFirst()
            .orElseThrow { AssertionError("missing template " + key) }
    }

    private fun templateString(key: String): String {
        val template = template(key)
        assertTrue(template is StringBasedPostfixTemplate)
        val file = PsiFileFactory.getInstance(getProject())
            .createFileFromText("Template.mnd", MondFileType.INSTANCE, "")
        return (template as StringBasedPostfixTemplate).getTemplateString(file)!!
    }
}
