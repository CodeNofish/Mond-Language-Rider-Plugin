package cool.nofish.mondlanguage

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class MondMemberCompletionTest : LightPlatformCodeInsightFixture4TestCase() {
    private fun completionAt(text: String): List<String> {
        myFixture.configureByText(MondFileType.INSTANCE, text)
        myFixture.completeBasic()
        val strings = myFixture.getLookupElementStrings()
        return strings ?: emptyList()
    }

    @Test
    fun testObjectLiteralFields() {
        val strings = completionAt("""
            var p = { x: 1, fun greet(n) { return n; } };
            p.<caret>
            """.trimIndent() + "\n")
        assertTrue(strings.toString(), strings.contains("x"))
        assertTrue(strings.toString(), strings.contains("greet"))
        assertFalse(strings.toString(), strings.contains("foreach"))
        assertFalse(strings.toString(), strings.contains("var"))
    }

    @Test
    fun testPrototypeFieldsAreMerged() {
        val strings = completionAt("""
            var base = { alpha: 1 };
            var obj = { beta: 2 };
            obj.setPrototypeAndLock(base);
            obj.<caret>
            """.trimIndent() + "\n")
        assertTrue(strings.toString(), strings.contains("alpha"))
        assertTrue(strings.toString(), strings.contains("beta"))
    }

    @Test
    fun testFactoryFunctionReturn() {
        val strings = completionAt("""
            fun make() { return { gamma: 3 }; }
            var made = make();
            made.<caret>
            """.trimIndent() + "\n")
        assertTrue(strings.toString(), strings.contains("gamma"))
    }

    @Test
    fun testCallMetaMethodReturn() {
        val strings = completionAt("""
            const factory = { __call: fun (name) { return { delta: name }; } };
            var item = factory("a");
            item.<caret>
            """.trimIndent() + "\n")
        assertTrue(strings.toString(), strings.contains("delta"))
    }

    @Test
    fun testStringValueMembers() {
        val strings = completionAt("""
            var text = "abc";
            text.<caret>
            """.trimIndent() + "\n")
        assertTrue(strings.toString(), strings.contains("toUpper"))
        assertTrue(strings.toString(), strings.contains("length"))
        assertTrue(strings.toString(), strings.contains("toString"))
    }

    @Test
    fun testArrayValueMembers() {
        val strings = completionAt("""
            var items = [1, 2];
            items.<caret>
            """.trimIndent() + "\n")
        assertTrue(strings.toString(), strings.contains("add"))
        assertTrue(strings.toString(), strings.contains("length"))
    }

    @Test
    fun testLibraryNamespaceMembers() {
        val strings = completionAt("var x = Math.<caret>\n")
        assertTrue(strings.toString(), strings.contains("abs"))
        assertTrue(strings.toString(), strings.contains("PI"))
        assertFalse(strings.toString(), strings.contains("var"))
    }

    @Test
    fun testUnknownQualifierStillOffersValueMembers() {
        val strings = completionAt("var x = foo().<caret>\n")
        assertTrue(strings.toString(), strings.contains("toString"))
        assertFalse(strings.toString(), strings.contains("foreach"))
    }
}
