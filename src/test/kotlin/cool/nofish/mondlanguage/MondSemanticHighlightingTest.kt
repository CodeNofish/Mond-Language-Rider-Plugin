package cool.nofish.mondlanguage

import com.intellij.psi.PsiElement
import com.intellij.psi.util.PsiTreeUtil
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.highlighting.MondSemanticRoles
import cool.nofish.mondlanguage.highlighting.MondSemanticRoles.Role
import cool.nofish.mondlanguage.psi.MondTypes
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondSemanticHighlightingTest : LightPlatformCodeInsightFixture4TestCase() {

    private val SOURCE = """
        import Utilities;
        const LIMIT = 1;
        fun sum(a, b) {
            var total = a + b;
            printLn(total);
            return total;
        }
        var config = { name: "mond" };
        """.trimIndent() + "\n"

    @Test
    fun testRolesForDeclarations() {
        myFixture.configureByText(MondFileType.INSTANCE, SOURCE)

        assertEquals(Role.CONST_DECLARATION, role("LIMIT", 0))
        assertEquals(Role.PARAMETER, role("a", 0))
        assertEquals(Role.LOCAL_VARIABLE, role("total", 0))
        assertEquals(Role.LOCAL_VARIABLE, role("config", 0))
    }

    @Test
    fun testRolesForUsages() {
        myFixture.configureByText(MondFileType.INSTANCE, SOURCE)

        assertEquals(Role.PARAMETER, role("a", 1))
        assertEquals(Role.LOCAL_VARIABLE, role("total", 1))
        assertEquals(Role.BUILTIN, role("printLn", 0))
    }

    @Test
    fun testSkipsModuleNamesObjectKeysAndMembers() {
        myFixture.configureByText(MondFileType.INSTANCE, SOURCE)

        assertEquals(Role.NONE, role("Utilities", 0))
        assertEquals(Role.NONE, role("name", 0))
    }

    @Test
    fun testColorSettingsExposeSemanticKeys() {
        val page = MondColorSettingsPage()
        val names: MutableList<String> = ArrayList()
        for (descriptor in page.getAttributeDescriptors()) {
            names.add(descriptor.getDisplayName())
        }
        assertTrue(names.contains("Local variables"))
        assertTrue(names.contains("Parameters"))
        assertTrue(names.contains("Imported symbols"))
        assertTrue(names.contains("Decorators"))
        assertTrue(names.contains("Host globals"))
        assertNotNull(page.getAdditionalHighlightingTagToDescriptorMap())
    }

    private fun role(identifier: String, occurrence: Int): Role {
        val matches: MutableList<PsiElement> = ArrayList()
        for (element in PsiTreeUtil.findChildrenOfType(myFixture.getFile(), PsiElement::class.java)) {
            if (element.getNode() != null && element.getNode().getElementType() === MondTypes.IDENTIFIER
                && identifier == element.getText()) {
                matches.add(element)
            }
        }
        assertTrue("missing identifier " + identifier, matches.size > occurrence)
        return MondSemanticRoles.roleOf(matches[occurrence])
    }
}
