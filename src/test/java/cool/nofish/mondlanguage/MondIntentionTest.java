package cool.nofish.mondlanguage;

import com.intellij.openapi.editor.Document;
import com.intellij.openapi.vfs.VirtualFile;
import com.intellij.psi.PsiFile;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import cool.nofish.mondlanguage.intentions.MondCreateModuleIntention;
import cool.nofish.mondlanguage.intentions.MondExportIntention;
import cool.nofish.mondlanguage.intentions.MondExtractFunctionIntention;
import org.jetbrains.annotations.NotNull;
import org.junit.Test;

public class MondIntentionTest extends LightPlatformCodeInsightFixture4TestCase {

    @Test
    public void testExportIntentionWrapsFunction() {
        String text = "fun helper() {\n}\n";
        myFixture.configureByText(MondFileType.INSTANCE, text);
        moveCaretTo("helper");

        MondExportIntention intention = new MondExportIntention();
        assertTrue(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()));
        intention.invoke(getProject(), myFixture.getEditor(), myFixture.getFile());

        assertEquals("export fun helper() {\n}\n", text());
    }

    @Test
    public void testExportIntentionKeepsDecorators() {
        myFixture.configureByText(MondFileType.INSTANCE, "@decorate\nfun helper() {\n}\n");
        moveCaretTo("helper");

        MondExportIntention intention = new MondExportIntention();
        assertTrue(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()));
        intention.invoke(getProject(), myFixture.getEditor(), myFixture.getFile());

        assertEquals("@decorate\nexport fun helper() {\n}\n", text());
    }

    @Test
    public void testExportIntentionSkipsVariables() {
        myFixture.configureByText(MondFileType.INSTANCE, "var value = 1;\n");
        moveCaretTo("value");

        MondExportIntention intention = new MondExportIntention();
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()));
    }

    @Test
    public void testExportIntentionSkipsNestedFunctions() {
        myFixture.configureByText(MondFileType.INSTANCE, "fun outer() {\n    fun inner() {\n    }\n}\n");
        moveCaretTo("inner");

        MondExportIntention intention = new MondExportIntention();
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()));
    }

    @Test
    public void testExportIntentionSkipsAlreadyExported() {
        myFixture.configureByText(MondFileType.INSTANCE, "export fun helper() {\n}\n");
        moveCaretTo("helper");

        MondExportIntention intention = new MondExportIntention();
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()));
    }

    @Test
    public void testExtractFunctionUsesFreeVariablesAsParameters() {
        String prefix = "fun outer() {\n    var count = 1;\n    ";
        String statement = "printLn(count);";
        String suffix = "\n}\n";
        myFixture.configureByText(MondFileType.INSTANCE, prefix + statement + suffix);
        select(prefix.length(), prefix.length() + statement.length());

        MondExtractFunctionIntention intention = new MondExtractFunctionIntention();
        assertTrue(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()));
        intention.invoke(getProject(), myFixture.getEditor(), myFixture.getFile());

        String result = text();
        assertTrue(result, result.contains("extracted(count);"));
        assertTrue(result, result.contains("fun extracted(count) {"));
        assertTrue(result, result.contains("printLn(count);"));
    }

    @Test
    public void testExtractFunctionRejectsFlowControl() {
        String prefix = "fun outer() {\n    ";
        String statement = "return 1;";
        myFixture.configureByText(MondFileType.INSTANCE, prefix + statement + "\n}\n");
        select(prefix.length(), prefix.length() + statement.length());

        MondExtractFunctionIntention intention = new MondExtractFunctionIntention();
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()));
    }

    @Test
    public void testExtractFunctionRejectsPartialStatements() {
        String prefix = "fun outer() {\n    var count = 1;\n    printLn(count);\n}\n";
        myFixture.configureByText(MondFileType.INSTANCE, prefix);
        int start = prefix.indexOf("printLn");
        select(start, start + 4);

        MondExtractFunctionIntention intention = new MondExtractFunctionIntention();
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()));
    }

    @Test
    public void testCreateModuleIntentionCreatesFile() {
        myFixture.configureByText(MondFileType.INSTANCE, "import MissingModule;\n");
        moveCaretTo("MissingModule");

        MondCreateModuleIntention intention = new MondCreateModuleIntention();
        assertTrue(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()));
        intention.invoke(getProject(), myFixture.getEditor(), myFixture.getFile());

        VirtualFile directory = myFixture.getFile().getVirtualFile().getParent();
        assertNotNull(directory);
        assertNotNull(directory.findChild("MissingModule.mnd"));
    }

    @Test
    public void testCreateModuleIntentionSkipsResolvedModules() {
        myFixture.addFileToProject("Existing.mnd", "export const VALUE = 1;\n");
        myFixture.configureByText(MondFileType.INSTANCE, "import Existing;\n");
        moveCaretTo("Existing");

        MondCreateModuleIntention intention = new MondCreateModuleIntention();
        assertFalse(intention.isAvailable(getProject(), myFixture.getEditor(), myFixture.getFile()));
    }

    private void moveCaretTo(@NotNull String marker) {
        int offset = text().indexOf(marker);
        assertTrue("missing marker " + marker, offset >= 0);
        myFixture.getEditor().getCaretModel().moveToOffset(offset);
    }

    private void select(int start, int end) {
        myFixture.getEditor().getSelectionModel().setSelection(start, end);
    }

    private @NotNull String text() {
        return getEditorText();
    }

    private @NotNull String getEditorText() {
        PsiFile file = myFixture.getFile();
        assertNotNull(file);
        Document document = myFixture.getEditor().getDocument();
        return document.getText();
    }
}
