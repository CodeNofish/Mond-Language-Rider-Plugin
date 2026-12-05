package cool.nofish.mondlanguage

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.completion.MondLibrarySymbols
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class MondLibrarySymbolsTest : LightPlatformCodeInsightFixture4TestCase() {
    @Test
    fun testRealNamespacesArePresent() {
        assertEquals(
            setOf("Math", "Random", "Json", "Char", "Async", "Task",
                "TaskCompletionSource", "CancellationTokenSource", "CancellationToken"),
            MondLibrarySymbols.namespaceNames().toSet()
        )
        for (namespace in MondLibrarySymbols.namespaceNames()) {
            assertFalse(namespace, MondLibrarySymbols.namespaceMembers(namespace).isEmpty())
        }
    }

    @Test
    fun testMetaMethodsAreComplete() {
        val metaMethods = MondLibrarySymbols.metaMethods()
        assertEquals(26, metaMethods.size)
        assertEquals(metaMethods.size, HashSet(metaMethods).size)
        for (expected in listOf("__call", "__eq", "__string", "__add", "__serialize", "__hash")) {
            assertTrue(expected, MondLibrarySymbols.isMetaMethod(expected))
        }
    }

    @Test
    fun testValueMembers() {
        for (kind in listOf(MondLibrarySymbols.ValueKind.STRING,
                MondLibrarySymbols.ValueKind.ARRAY, MondLibrarySymbols.ValueKind.OBJECT)) {
            assertTrue(kind.name, MondLibrarySymbols.allMembers(kind).contains("length"))
        }
        for (member in MondLibrarySymbols.anyMembers()) {
            for (kind in MondLibrarySymbols.ValueKind.values()) {
                assertTrue(kind.name + " misses " + member,
                    MondLibrarySymbols.allMembers(kind).contains(member))
            }
        }
        assertTrue(MondLibrarySymbols.allMembers(MondLibrarySymbols.ValueKind.NUMBER).contains("isNaN"))
        assertTrue(MondLibrarySymbols.allMembers(MondLibrarySymbols.ValueKind.FUNCTION).contains("getName"))
    }

    @Test
    fun testPseudoNamespacesRemovedFromBuiltins() {
        for (removed in listOf("Operators", "Parse", "Proxy", "Require", "Type", "Object",
                "String", "Array")) {
            assertFalse(removed, MondUtil.builtins(getProject()).contains(removed))
            assertFalse(removed, MondLibrarySymbols.isNamespace(removed))
        }
        assertEquals(MondUtil.builtins(getProject()).size,
            HashSet(MondUtil.builtins(getProject())).size)
    }

    @Test
    fun testNamespacesAreNotKeywords() {
        for (namespace in MondLibrarySymbols.namespaceNames()) {
            assertFalse(namespace, MondUtil.keywords().contains(namespace))
        }
    }
}
