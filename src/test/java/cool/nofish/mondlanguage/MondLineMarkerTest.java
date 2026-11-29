package cool.nofish.mondlanguage;

import com.intellij.codeInsight.daemon.RelatedItemLineMarkerInfo;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.util.PsiTreeUtil;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.jetbrains.annotations.NotNull;
import org.junit.Test;

import java.util.ArrayList;
import java.util.List;

public class MondLineMarkerTest extends LightPlatformCodeInsightFixture4TestCase {
    private final MondLineMarkerProvider provider = new MondLineMarkerProvider();

    @Override
    protected void tearDown() throws Exception {
        MondProjectSettings settings = MondProjectSettings.getInstance(getProject());
        settings.setProvidedGlobals(List.of());
        super.tearDown();
    }

    @Test
    public void testImportNavigatesToModule() {
        myFixture.addFileToProject("Util.mnd", "export fun twice(x) -> x * 2;\n");
        PsiFile file = myFixture.configureByText("Main.mnd", "import Util;\n");

        List<RelatedItemLineMarkerInfo<?>> markers = markers(file);
        assertTrue(markers.toString(), markers.stream()
                .anyMatch(marker -> tooltip(marker) != null
                        && tooltip(marker).contains("Module 'Util'")));
    }

    @Test
    public void testUnresolvedImportHasNoMarker() {
        PsiFile file = myFixture.configureByText("Main.mnd", "import Missing;\n");

        assertTrue(markers(file).stream()
                .noneMatch(marker -> tooltip(marker) != null
                        && tooltip(marker).contains("Module 'Missing'")));
    }

    @Test
    public void testDecoratorNavigatesToDecoratedDeclaration() {
        PsiFile file = myFixture.configureByText("Main.mnd",
                "fun deco(f) -> f;\n@deco\nfun target() -> 1;\n");

        assertTrue(markers(file).stream()
                .anyMatch(marker -> tooltip(marker) != null
                        && tooltip(marker).contains("Decorated declaration 'target'")));
    }

    @Test
    public void testExportedDeclarationShowsImporters() {
        PsiFile module = myFixture.addFileToProject("Util.mnd", "export fun twice(x) -> x * 2;\n");
        myFixture.addFileToProject("Main.mnd", "import Util;\nvar y = Util.twice(2);\n");

        List<RelatedItemLineMarkerInfo<?>> markers = markers(module);
        assertTrue(markers.toString(), markers.stream()
                .anyMatch(marker -> tooltip(marker) != null
                        && tooltip(marker).contains("Imported by 1 module")));
    }

    @Test
    public void testExportedDeclarationWithoutImportersHasNoMarker() {
        PsiFile module = myFixture.addFileToProject("Util.mnd", "export fun twice(x) -> x * 2;\n");

        assertTrue(markers(module).stream()
                .noneMatch(marker -> tooltip(marker) != null
                        && tooltip(marker).contains("Imported by")));
    }

    @Test
    public void testDeclareGlobalsBindingIsMarkedAsHostGlobal() {
        PsiFile file = myFixture.configureByText("Main.mnd", "__declare_globals Time, Random;\n");

        assertTrue(markers(file).stream()
                .anyMatch(marker -> tooltip(marker) != null
                        && tooltip(marker).contains("Host global 'Time'")));
    }

    @Test
    public void testConfiguredProvidedGlobalIsMarked() {
        MondProjectSettings.getInstance(getProject()).setProvidedGlobals(List.of("HostApi"));
        PsiFile file = myFixture.configureByText("Main.mnd", "HostApi.ping();\n");

        assertTrue(markers(file).stream()
                .anyMatch(marker -> tooltip(marker) != null
                        && tooltip(marker).contains("Injected global 'HostApi'")));
    }

    private static String tooltip(@NotNull RelatedItemLineMarkerInfo<?> marker) {
        return marker.getLineMarkerTooltip();
    }

    private List<RelatedItemLineMarkerInfo<?>> markers(@NotNull PsiFile file) {
        List<RelatedItemLineMarkerInfo<?>> result = new ArrayList<>();
        for (PsiElement element : PsiTreeUtil.findChildrenOfType(file, PsiElement.class)) {
            if (element.getFirstChild() == null) {
                provider.collectNavigationMarkers(element, result);
            }
        }
        return result;
    }
}
