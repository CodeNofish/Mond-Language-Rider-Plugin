package cool.nofish.mondlanguage

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondCompletionTest : LightPlatformCodeInsightFixture4TestCase() {
    @Test
    fun testKeywordAndLocalSymbolCompletion() {
        myFixture.configureByText(
            MondFileType.INSTANCE,
            "var alpha = 1;\nfun test() { <caret> }\n"
        )
        myFixture.completeBasic()
        val lookup = myFixture.getLookupElementStrings()
        assertNotNull(lookup)
        val lookupStrings = lookup!!
        assertTrue(lookupStrings.contains("alpha"))
        assertTrue(lookupStrings.contains("foreach"))
        assertTrue(lookupStrings.contains("print"))
    }

    @Test
    fun testDecoratorOnlyListsCallables() {
        myFixture.configureByText(
            MondFileType.INSTANCE,
            """
            fun wrap(f) { return f; }
            fun write(f) { return f; }
            var value = 1;
            @wr<caret>
            var target = 1;
            """.trimIndent() + "\n"
        )
        myFixture.completeBasic()
        val lookup = myFixture.getLookupElementStrings()
        assertNotNull(lookup)
        val lookupStrings = lookup!!
        assertTrue(lookupStrings.toString(), lookupStrings.contains("wrap"))
        assertFalse(lookupStrings.toString(), lookupStrings.contains("foreach"))
        assertFalse(lookupStrings.toString(), lookupStrings.contains("value"))
    }

    @Test
    fun testCallArgumentKeepsConstantsAndVariables() {
        myFixture.configureByText(
            MondFileType.INSTANCE,
            """
            var callback = 1;
            print(<caret>);
            """.trimIndent() + "\n"
        )
        myFixture.completeBasic()
        val lookup = myFixture.getLookupElementStrings()
        assertNotNull(lookup)
        val lookupStrings = lookup!!
        assertTrue(lookupStrings.toString(), lookupStrings.contains("callback"))
        assertTrue(lookupStrings.toString(), lookupStrings.contains("true"))
        assertFalse(lookupStrings.toString(), lookupStrings.contains("foreach"))
    }

    @Test
    fun testObjectKeyListsMetaMethods() {
        myFixture.configureByText(MondFileType.INSTANCE, "var o = { <caret> };\n")
        myFixture.completeBasic()
        val lookup = myFixture.getLookupElementStrings()
        assertNotNull(lookup)
        val lookupStrings = lookup!!
        assertTrue(lookupStrings.toString(), lookupStrings.contains("__add"))
        assertTrue(lookupStrings.toString(), lookupStrings.contains("__call"))
        assertFalse(lookupStrings.toString(), lookupStrings.contains("foreach"))
    }
}
