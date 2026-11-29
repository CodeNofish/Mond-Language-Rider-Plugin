package cool.nofish.mondlanguage;

import com.intellij.psi.PsiElement;
import com.intellij.psi.util.PsiTreeUtil;
import com.intellij.spellchecker.tokenizer.SpellcheckingStrategy;
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import cool.nofish.mondlanguage.psi.MondTypes;
import cool.nofish.mondlanguage.spellcheck.MondSpellcheckingStrategy;
import org.jetbrains.annotations.NotNull;
import org.junit.Test;

import java.util.List;

public class MondSpellcheckingTest extends LightPlatformCodeInsightFixture4TestCase {

    private static final String SOURCE = """
            // a commment with words
            import Utilities;
            var greeting = "hello wrold";
            """;

    @Test
    public void testCommentsAndStringsAreSpellchecked() {
        myFixture.configureByText(MondFileType.INSTANCE, SOURCE);
        MondSpellcheckingStrategy strategy = new MondSpellcheckingStrategy();

        assertNotSame(SpellcheckingStrategy.EMPTY_TOKENIZER, strategy.getTokenizer(leaf(MondTypes.LINE_COMMENT)));
        assertNotSame(SpellcheckingStrategy.EMPTY_TOKENIZER, strategy.getTokenizer(leaf(MondTypes.STRING)));
    }

    @Test
    public void testCodeIdentifiersAreNotSpellchecked() {
        myFixture.configureByText(MondFileType.INSTANCE, SOURCE);
        MondSpellcheckingStrategy strategy = new MondSpellcheckingStrategy();

        List<PsiElement> identifiers = leaves(MondTypes.IDENTIFIER);
        assertFalse(identifiers.isEmpty());
        for (PsiElement identifier : identifiers) {
            assertSame(SpellcheckingStrategy.EMPTY_TOKENIZER, strategy.getTokenizer(identifier));
        }
    }

    private @NotNull PsiElement leaf(@NotNull com.intellij.psi.tree.IElementType type) {
        List<PsiElement> leaves = leaves(type);
        assertFalse("no leaf of type " + type, leaves.isEmpty());
        return leaves.get(0);
    }

    private @NotNull List<PsiElement> leaves(@NotNull com.intellij.psi.tree.IElementType type) {
        List<PsiElement> result = new java.util.ArrayList<>();
        for (PsiElement element : PsiTreeUtil.findChildrenOfType(myFixture.getFile(), PsiElement.class)) {
            if (element.getNode() != null && element.getNode().getElementType() == type) {
                result.add(element);
            }
        }
        return result;
    }
}
