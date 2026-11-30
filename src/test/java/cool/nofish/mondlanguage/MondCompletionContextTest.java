package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import cool.nofish.mondlanguage.completion.MondCompletionContext;
import org.junit.Test;

public class MondCompletionContextTest extends LightPlatformCodeInsightFixture4TestCase {
    private MondCompletionContext.Kind detect(String text) {
        myFixture.configureByText(MondFileType.INSTANCE, text);
        int offset = Math.max(0, myFixture.getCaretOffset() - 1);
        PsiElement leaf = myFixture.getFile().findElementAt(offset);
        assertNotNull(leaf);
        return MondCompletionContext.detect(leaf);
    }

    @Test
    public void testModuleReference() {
        assertEquals(MondCompletionContext.Kind.MODULE_REFERENCE, detect("import Util<caret>;\n"));
    }

    @Test
    public void testImportBinding() {
        assertEquals(MondCompletionContext.Kind.IMPORT_BINDING,
                detect("from Util import { alph<caret> };\n"));
    }

    @Test
    public void testMemberAccess() {
        assertEquals(MondCompletionContext.Kind.MEMBER, detect("var x = Math.ab<caret>;\n"));
    }

    @Test
    public void testMemberAccessAfterCall() {
        assertEquals(MondCompletionContext.Kind.MEMBER, detect("var x = foo().bar<caret>;\n"));
        myFixture.configureByText(MondFileType.INSTANCE, "var x = foo().bar<caret>;\n");
        PsiElement leaf = myFixture.getFile().findElementAt(myFixture.getCaretOffset() - 1);
        assertNull(MondCompletionContext.qualifierText(leaf));
    }

    @Test
    public void testDecorator() {
        assertEquals(MondCompletionContext.Kind.DECORATOR, detect("@wrap<caret>\nfun target() {}\n"));
    }

    @Test
    public void testDecoratorArgumentIsCallArgument() {
        assertEquals(MondCompletionContext.Kind.CALL_ARGUMENT,
                detect("@wrap(arg<caret>)\nfun target() {}\n"));
    }

    @Test
    public void testObjectKey() {
        assertEquals(MondCompletionContext.Kind.OBJECT_KEY, detect("var o = { ke<caret> };\n"));
    }

    @Test
    public void testObjectValueIsNotKey() {
        assertEquals(MondCompletionContext.Kind.GENERAL, detect("var o = { key: val<caret> };\n"));
    }

    @Test
    public void testStringIndex() {
        assertEquals(MondCompletionContext.Kind.OBJECT_KEY, detect("var o = {};\nvar v = o[\"__a<caret>\"];\n"));
    }

    @Test
    public void testCallArgument() {
        assertEquals(MondCompletionContext.Kind.CALL_ARGUMENT, detect("print(x<caret>);\n"));
    }

    @Test
    public void testGeneral() {
        assertEquals(MondCompletionContext.Kind.GENERAL, detect("fun test() { int<caret> }\n"));
    }

    @Test
    public void testComment() {
        assertEquals(MondCompletionContext.Kind.NONE, detect("var a = 1;\n// note<caret>\n"));
    }

    @Test
    public void testString() {
        assertEquals(MondCompletionContext.Kind.NONE, detect("var s = \"abc<caret>\";\n"));
    }

    @Test
    public void testQualifierText() {
        myFixture.configureByText(MondFileType.INSTANCE, "var x = Math.ab<caret>;\n");
        PsiElement leaf = myFixture.getFile().findElementAt(myFixture.getCaretOffset() - 1);
        assertEquals("Math", MondCompletionContext.qualifierText(leaf));
        assertNotNull(MondCompletionContext.qualifierLeaf(leaf));
    }
}
