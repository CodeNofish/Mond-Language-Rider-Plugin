package cool.nofish.mondlanguage;

import com.intellij.psi.PsiErrorElement;
import com.intellij.psi.PsiFile;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.junit.Test;

import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.List;

public class OfficialSampleDiagnosticsTest extends LightPlatformCodeInsightFixture4TestCase {
    @Override
    protected void tearDown() throws Exception {
        MondProjectSettings settings = MondProjectSettings.getInstance(getProject());
        settings.setSearchDirectories(List.of("."));
        settings.setSearchBesideScript(true);
        settings.setUseImplicitGlobals(false);
        settings.setMakeRootDeclarationsGlobal(false);
        settings.setProvidedGlobals(List.of());
        super.tearDown();
    }

    @Test
    public void testOfficialSamplesHaveNoDiagnostics() throws Exception {
        Path root = Path.of(".source", "Sample");
        assertTrue("Official samples missing: " + root.toAbsolutePath(), Files.isDirectory(root));

        List<Path> files;
        try (var stream = Files.walk(root)) {
            files = stream.filter(Files::isRegularFile)
                    .filter(path -> MondUtil.hasModuleExtension(path.getFileName().toString()))
                    .sorted(Comparator.comparing(Path::toString))
                    .toList();
        }
        assertFalse("No official sample files found", files.isEmpty());

        for (Path path : files) {
            String relative = root.relativize(path).toString().replace('\\', '/');
            String text = Files.readString(path, StandardCharsets.UTF_8);
            PsiFile file = myFixture.addFileToProject(relative, text);

            List<PsiErrorElement> parseErrors = new ArrayList<>();
            collectParseErrors(file, parseErrors);
            assertTrue(relative + " must parse cleanly: " + parseErrors.stream()
                    .map(error -> error.getTextRange() + " " + error.getErrorDescription()).toList(),
                    parseErrors.isEmpty());

            List<MondDiagnostics.Diagnostic> diagnostics = MondFileAnalysis.diagnostics(file);
            assertTrue(relative + " must be semantically clean: " + diagnostics, diagnostics.isEmpty());
        }
    }

    private static void collectParseErrors(PsiFile file, List<PsiErrorElement> result) {
        if (file == null) return;
        for (PsiErrorElement error : com.intellij.psi.util.PsiTreeUtil.findChildrenOfType(
                file, PsiErrorElement.class)) {
            result.add(error);
        }
    }
}
