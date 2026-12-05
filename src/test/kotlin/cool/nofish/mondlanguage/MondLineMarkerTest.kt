package cool.nofish.mondlanguage

import com.intellij.codeInsight.daemon.RelatedItemLineMarkerInfo
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.util.PsiTreeUtil
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class MondLineMarkerTest : LightPlatformCodeInsightFixture4TestCase() {
    private val provider = MondLineMarkerProvider()

    override fun tearDown() {
        val settings = MondProjectSettings.getInstance(getProject())
        settings.setProvidedGlobals(emptyList<String>())
        super.tearDown()
    }

    @Test
    fun testImportNavigatesToModule() {
        myFixture.addFileToProject("Util.mnd", "export fun twice(x) -> x * 2;\n")
        val file = myFixture.configureByText("Main.mnd", "import Util;\n")

        val markers = markers(file)
        assertTrue(markers.toString(), markers.stream()
            .anyMatch { marker -> tooltip(marker)?.contains("Module 'Util'") == true })
    }

    @Test
    fun testUnresolvedImportHasNoMarker() {
        val file = myFixture.configureByText("Main.mnd", "import Missing;\n")

        assertTrue(markers(file).stream()
            .noneMatch { marker -> tooltip(marker)?.contains("Module 'Missing'") == true })
    }

    @Test
    fun testDecoratorNavigatesToDecoratedDeclaration() {
        val file = myFixture.configureByText("Main.mnd",
            "fun deco(f) -> f;\n@deco\nfun target() -> 1;\n")

        assertTrue(markers(file).stream()
            .anyMatch { marker -> tooltip(marker)?.contains("Decorated declaration 'target'") == true })
    }

    @Test
    fun testExportedDeclarationShowsImporters() {
        val module = myFixture.addFileToProject("Util.mnd", "export fun twice(x) -> x * 2;\n")
        myFixture.addFileToProject("Main.mnd", "import Util;\nvar y = Util.twice(2);\n")

        val markers = markers(module)
        assertTrue(markers.toString(), markers.stream()
            .anyMatch { marker -> tooltip(marker)?.contains("Imported by 1 module") == true })
    }

    @Test
    fun testExportedDeclarationWithoutImportersHasNoMarker() {
        val module = myFixture.addFileToProject("Util.mnd", "export fun twice(x) -> x * 2;\n")

        assertTrue(markers(module).stream()
            .noneMatch { marker -> tooltip(marker)?.contains("Imported by") == true })
    }

    @Test
    fun testDeclareGlobalsBindingIsMarkedAsHostGlobal() {
        val file = myFixture.configureByText("Main.mnd", "__declare_globals Time, Random;\n")

        assertTrue(markers(file).stream()
            .anyMatch { marker -> tooltip(marker)?.contains("Host global 'Time'") == true })
    }

    @Test
    fun testConfiguredProvidedGlobalIsMarked() {
        MondProjectSettings.getInstance(getProject()).setProvidedGlobals(listOf("HostApi"))
        val file = myFixture.configureByText("Main.mnd", "HostApi.ping();\n")

        assertTrue(markers(file).stream()
            .anyMatch { marker -> tooltip(marker)?.contains("Injected global 'HostApi'") == true })
    }

    private fun tooltip(marker: RelatedItemLineMarkerInfo<*>): String? = marker.getLineMarkerTooltip()

    private fun markers(file: PsiFile): List<RelatedItemLineMarkerInfo<*>> {
        val result: MutableList<RelatedItemLineMarkerInfo<*>> = ArrayList()
        for (element in PsiTreeUtil.findChildrenOfType(file, PsiElement::class.java)) {
            if (element.getFirstChild() == null) {
                provider.collectNavigationMarkers(element, result)
            }
        }
        return result
    }
}
