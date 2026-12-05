package cool.nofish.mondlanguage

import com.intellij.psi.PsiErrorElement
import com.intellij.psi.PsiFile
import com.intellij.psi.util.PsiTreeUtil
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test
import java.nio.charset.StandardCharsets
import java.nio.file.Files
import java.nio.file.Path
import java.util.Comparator

class OfficialSampleDiagnosticsTest : LightPlatformCodeInsightFixture4TestCase() {
    override fun tearDown() {
        val settings = MondProjectSettings.getInstance(getProject())
        settings.setSearchDirectories(listOf("."))
        settings.setSearchBesideScript(true)
        settings.setUseImplicitGlobals(false)
        settings.setMakeRootDeclarationsGlobal(false)
        settings.setProvidedGlobals(emptyList<String>())
        super.tearDown()
    }

    @Test
    fun testOfficialSamplesHaveNoDiagnostics() {
        val root = Path.of(".source", "Sample")
        assertTrue("Official samples missing: " + root.toAbsolutePath(), Files.isDirectory(root))

        val stream = Files.walk(root)
        val files: List<Path>
        try {
            files = stream.filter { Files.isRegularFile(it) }
                .filter { path -> MondUtil.hasModuleExtension(path.getFileName().toString()) }
                .sorted(Comparator.comparing<Path, String> { it.toString() })
                .toList()
        } finally {
            stream.close()
        }
        assertFalse("No official sample files found", files.isEmpty())

        for (path in files) {
            val relative = root.relativize(path).toString().replace('\\', '/')
            val text = Files.readString(path, StandardCharsets.UTF_8)
            val file = myFixture.addFileToProject(relative, text)

            val parseErrors: MutableList<PsiErrorElement> = ArrayList()
            collectParseErrors(file, parseErrors)
            assertTrue(relative + " must parse cleanly: " + parseErrors.stream()
                .map { error -> error.getTextRange().toString() + " " + error.getErrorDescription() }
                .toList(), parseErrors.isEmpty())

            val diagnostics = MondFileAnalysis.diagnostics(file)
            assertTrue(relative + " must be semantically clean: " + diagnostics, diagnostics.isEmpty())
        }
    }

    private fun collectParseErrors(file: PsiFile?, result: MutableList<PsiErrorElement>) {
        if (file == null) return
        for (error in PsiTreeUtil.findChildrenOfType(file, PsiErrorElement::class.java)) {
            result.add(error)
        }
    }
}
