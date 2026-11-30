package cool.nofish.mondlanguage;

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import cool.nofish.mondlanguage.completion.MondLibrarySymbols;
import org.junit.Test;

import java.util.HashSet;
import java.util.List;
import java.util.Set;

public class MondLibrarySymbolsTest extends LightPlatformCodeInsightFixture4TestCase {
    @Test
    public void testRealNamespacesArePresent() {
        assertEquals(Set.of("Math", "Random", "Json", "Char", "Async", "Task",
                "TaskCompletionSource", "CancellationTokenSource", "CancellationToken"),
                Set.copyOf(MondLibrarySymbols.namespaceNames()));
        for (String namespace : MondLibrarySymbols.namespaceNames()) {
            assertFalse(namespace, MondLibrarySymbols.namespaceMembers(namespace).isEmpty());
        }
    }

    @Test
    public void testMetaMethodsAreComplete() {
        List<String> metaMethods = MondLibrarySymbols.metaMethods();
        assertEquals(26, metaMethods.size());
        assertEquals(metaMethods.size(), new HashSet<>(metaMethods).size());
        for (String expected : List.of("__call", "__eq", "__string", "__add", "__serialize", "__hash")) {
            assertTrue(expected, MondLibrarySymbols.isMetaMethod(expected));
        }
    }

    @Test
    public void testValueMembers() {
        for (MondLibrarySymbols.ValueKind kind : List.of(MondLibrarySymbols.ValueKind.STRING,
                MondLibrarySymbols.ValueKind.ARRAY, MondLibrarySymbols.ValueKind.OBJECT)) {
            assertTrue(kind.name(), MondLibrarySymbols.allMembers(kind).contains("length"));
        }
        for (String member : MondLibrarySymbols.anyMembers()) {
            for (MondLibrarySymbols.ValueKind kind : MondLibrarySymbols.ValueKind.values()) {
                assertTrue(kind.name() + " misses " + member,
                        MondLibrarySymbols.allMembers(kind).contains(member));
            }
        }
        assertTrue(MondLibrarySymbols.allMembers(MondLibrarySymbols.ValueKind.NUMBER).contains("isNaN"));
        assertTrue(MondLibrarySymbols.allMembers(MondLibrarySymbols.ValueKind.FUNCTION).contains("getName"));
    }

    @Test
    public void testPseudoNamespacesRemovedFromBuiltins() {
        for (String removed : List.of("Operators", "Parse", "Proxy", "Require", "Type", "Object",
                "String", "Array")) {
            assertFalse(removed, MondUtil.builtins(getProject()).contains(removed));
            assertFalse(removed, MondLibrarySymbols.isNamespace(removed));
        }
        assertEquals(MondUtil.builtins(getProject()).size(),
                new HashSet<>(MondUtil.builtins(getProject())).size());
    }

    @Test
    public void testNamespacesAreNotKeywords() {
        for (String namespace : MondLibrarySymbols.namespaceNames()) {
            assertFalse(namespace, MondUtil.keywords().contains(namespace));
        }
    }
}
