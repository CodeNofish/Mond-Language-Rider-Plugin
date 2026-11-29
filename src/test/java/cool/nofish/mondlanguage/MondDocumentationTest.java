package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.jetbrains.annotations.NotNull;
import org.junit.Test;

public class MondDocumentationTest extends LightPlatformCodeInsightFixture4TestCase {
    private final MondDocumentationProvider provider = new MondDocumentationProvider();

    @Test
    public void testFunctionDocumentationContainsSignatureCommentAndExport() {
        PsiFile file = myFixture.addFileToProject("Util.mnd",
                "// Doubles the value.\nexport fun twice(x) -> x * 2;\n");

        PsiElement declaration = declarationNamed(file, "twice");
        assertNotNull(declaration);
        String doc = provider.generateDoc(declaration, null);
        assertNotNull(doc);
        assertTrue(doc, doc.contains("fun twice(x)"));
        assertTrue(doc, doc.contains("exported"));
        assertTrue(doc, doc.contains("Doubles the value"));
        assertTrue(doc, doc.contains("x"));
    }

    @Test
    public void testFunctionWithoutCommentStillHasSignature() {
        PsiFile file = myFixture.addFileToProject("Plain.mnd", "seq ticks() -> yield 1;\n");

        PsiElement declaration = declarationNamed(file, "ticks");
        assertNotNull(declaration);
        String doc = provider.generateDoc(declaration, null);
        assertNotNull(doc);
        assertTrue(doc, doc.contains("seq ticks()"));
        assertFalse(doc, doc.contains("exported"));
    }

    @Test
    public void testModuleDocumentationListsExportedSymbols() {
        myFixture.addFileToProject("Util.mnd",
                "export fun twice(x) -> x * 2;\nexport const LIMIT = 3;\nfun hidden() -> 1;\n");
        myFixture.configureByText("Main.mnd", "import Uti<caret>l;\n");

        String doc = provider.generateDoc(elementAtCaret(), null);
        assertNotNull(doc);
        assertTrue(doc, doc.contains("module Util"));
        assertTrue(doc, doc.contains("Exports"));
        assertTrue(doc, doc.contains("fun twice"));
        assertTrue(doc, doc.contains("const LIMIT"));
        assertFalse(doc, doc.contains("hidden"));
    }

    @Test
    public void testUnresolvedModuleDegradesGracefully() {
        myFixture.configureByText("Main.mnd", "import Mis<caret>sing;\n");

        String doc = provider.generateDoc(elementAtCaret(), null);
        assertNotNull(doc);
        assertTrue(doc, doc.contains("Module not found"));
    }

    @Test
    public void testQuickNavigateInfoIsSingleLineSignature() {
        PsiFile file = myFixture.addFileToProject("Util.mnd", "export fun twice(x) -> x * 2;\n");

        PsiElement declaration = declarationNamed(file, "twice");
        assertNotNull(declaration);
        String info = provider.getQuickNavigateInfo(declaration, null);
        assertNotNull(info);
        assertTrue(info, info.contains("fun twice(x)"));
        assertFalse(info, info.contains("\n"));
    }

    private PsiElement elementAtCaret() {
        PsiElement element = myFixture.getFile().findElementAt(myFixture.getEditor().getCaretModel().getOffset());
        assertNotNull(element);
        return element;
    }

    private static PsiElement declarationNamed(@NotNull PsiFile file, @NotNull String name) {
        for (PsiElement declaration : MondUtil.declarationsInFile(file)) {
            if (name.equals(MondUtil.nameOf(declaration))) {
                return declaration;
            }
        }
        return null;
    }
}
