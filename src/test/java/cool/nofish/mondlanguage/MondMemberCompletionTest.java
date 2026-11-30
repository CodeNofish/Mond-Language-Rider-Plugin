package cool.nofish.mondlanguage;

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.junit.Test;

import java.util.List;

public class MondMemberCompletionTest extends LightPlatformCodeInsightFixture4TestCase {
    private List<String> completionAt(String text) {
        myFixture.configureByText(MondFileType.INSTANCE, text);
        myFixture.completeBasic();
        List<String> strings = myFixture.getLookupElementStrings();
        return strings == null ? List.of() : strings;
    }

    @Test
    public void testObjectLiteralFields() {
        List<String> strings = completionAt("""
                var p = { x: 1, fun greet(n) { return n; } };
                p.<caret>
                """);
        assertTrue(strings.toString(), strings.contains("x"));
        assertTrue(strings.toString(), strings.contains("greet"));
        assertFalse(strings.toString(), strings.contains("foreach"));
        assertFalse(strings.toString(), strings.contains("var"));
    }

    @Test
    public void testPrototypeFieldsAreMerged() {
        List<String> strings = completionAt("""
                var base = { alpha: 1 };
                var obj = { beta: 2 };
                obj.setPrototypeAndLock(base);
                obj.<caret>
                """);
        assertTrue(strings.toString(), strings.contains("alpha"));
        assertTrue(strings.toString(), strings.contains("beta"));
    }

    @Test
    public void testFactoryFunctionReturn() {
        List<String> strings = completionAt("""
                fun make() { return { gamma: 3 }; }
                var made = make();
                made.<caret>
                """);
        assertTrue(strings.toString(), strings.contains("gamma"));
    }

    @Test
    public void testCallMetaMethodReturn() {
        List<String> strings = completionAt("""
                const factory = { __call: fun (name) { return { delta: name }; } };
                var item = factory("a");
                item.<caret>
                """);
        assertTrue(strings.toString(), strings.contains("delta"));
    }

    @Test
    public void testStringValueMembers() {
        List<String> strings = completionAt("""
                var text = "abc";
                text.<caret>
                """);
        assertTrue(strings.toString(), strings.contains("toUpper"));
        assertTrue(strings.toString(), strings.contains("length"));
        assertTrue(strings.toString(), strings.contains("toString"));
    }

    @Test
    public void testArrayValueMembers() {
        List<String> strings = completionAt("""
                var items = [1, 2];
                items.<caret>
                """);
        assertTrue(strings.toString(), strings.contains("add"));
        assertTrue(strings.toString(), strings.contains("length"));
    }

    @Test
    public void testLibraryNamespaceMembers() {
        List<String> strings = completionAt("var x = Math.<caret>\n");
        assertTrue(strings.toString(), strings.contains("abs"));
        assertTrue(strings.toString(), strings.contains("PI"));
        assertFalse(strings.toString(), strings.contains("var"));
    }

    @Test
    public void testUnknownQualifierStillOffersValueMembers() {
        List<String> strings = completionAt("var x = foo().<caret>\n");
        assertTrue(strings.toString(), strings.contains("toString"));
        assertFalse(strings.toString(), strings.contains("foreach"));
    }
}
