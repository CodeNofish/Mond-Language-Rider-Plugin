package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import com.intellij.psi.util.PsiTreeUtil;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import cool.nofish.mondlanguage.highlighting.MondSemanticRoles;
import cool.nofish.mondlanguage.highlighting.MondSemanticRoles.Role;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.junit.Test;

import java.util.ArrayList;
import java.util.List;

public class MondSemanticHighlightingTest extends LightPlatformCodeInsightFixture4TestCase {

    private static final String SOURCE = """
            import Utilities;
            const LIMIT = 1;
            fun sum(a, b) {
                var total = a + b;
                printLn(total);
                return total;
            }
            var config = { name: "mond" };
            """;

    @Test
    public void testRolesForDeclarations() {
        myFixture.configureByText(MondFileType.INSTANCE, SOURCE);

        assertEquals(Role.CONST_DECLARATION, role("LIMIT", 0));
        assertEquals(Role.PARAMETER, role("a", 0));
        assertEquals(Role.LOCAL_VARIABLE, role("total", 0));
        assertEquals(Role.LOCAL_VARIABLE, role("config", 0));
    }

    @Test
    public void testRolesForUsages() {
        myFixture.configureByText(MondFileType.INSTANCE, SOURCE);

        assertEquals(Role.PARAMETER, role("a", 1));
        assertEquals(Role.LOCAL_VARIABLE, role("total", 1));
        assertEquals(Role.BUILTIN, role("printLn", 0));
    }

    @Test
    public void testSkipsModuleNamesObjectKeysAndMembers() {
        myFixture.configureByText(MondFileType.INSTANCE, SOURCE);

        assertEquals(Role.NONE, role("Utilities", 0));
        assertEquals(Role.NONE, role("name", 0));
    }

    @Test
    public void testColorSettingsExposeSemanticKeys() {
        MondColorSettingsPage page = new MondColorSettingsPage();
        List<String> names = new ArrayList<>();
        for (var descriptor : page.getAttributeDescriptors()) {
            names.add(descriptor.getDisplayName());
        }
        assertTrue(names.contains("Local variables"));
        assertTrue(names.contains("Parameters"));
        assertTrue(names.contains("Imported symbols"));
        assertTrue(names.contains("Decorators"));
        assertTrue(names.contains("Host globals"));
        assertNotNull(page.getAdditionalHighlightingTagToDescriptorMap());
    }

    private @NotNull Role role(@NotNull String identifier, int occurrence) {
        List<PsiElement> matches = new ArrayList<>();
        for (PsiElement element : PsiTreeUtil.findChildrenOfType(myFixture.getFile(), PsiElement.class)) {
            if (element.getNode() != null && element.getNode().getElementType() == MondTypes.IDENTIFIER
                    && identifier.equals(element.getText())) {
                matches.add(element);
            }
        }
        assertTrue("missing identifier " + identifier, matches.size() > occurrence);
        return MondSemanticRoles.roleOf(matches.get(occurrence));
    }
}
