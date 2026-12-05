package cool.nofish.mondlanguage

import com.intellij.psi.PsiElement
import com.intellij.psi.tree.IElementType
import com.intellij.psi.util.PsiTreeUtil
import com.intellij.spellchecker.tokenizer.SpellcheckingStrategy
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.psi.MondTypes
import cool.nofish.mondlanguage.spellcheck.MondSpellcheckingStrategy
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotSame
import org.junit.Assert.assertSame
import org.junit.Test

class MondSpellcheckingTest : LightPlatformCodeInsightFixture4TestCase() {

    private val SOURCE = """
        // a commment with words
        import Utilities;
        var greeting = "hello wrold";
        """.trimIndent() + "\n"

    @Test
    fun testCommentsAndStringsAreSpellchecked() {
        myFixture.configureByText(MondFileType.INSTANCE, SOURCE)
        val strategy = MondSpellcheckingStrategy()

        assertNotSame(SpellcheckingStrategy.EMPTY_TOKENIZER, strategy.getTokenizer(leaf(MondTypes.LINE_COMMENT)))
        assertNotSame(SpellcheckingStrategy.EMPTY_TOKENIZER, strategy.getTokenizer(leaf(MondTypes.STRING)))
    }

    @Test
    fun testCodeIdentifiersAreNotSpellchecked() {
        myFixture.configureByText(MondFileType.INSTANCE, SOURCE)
        val strategy = MondSpellcheckingStrategy()

        val identifiers = leaves(MondTypes.IDENTIFIER)
        assertFalse(identifiers.isEmpty())
        for (identifier in identifiers) {
            assertSame(SpellcheckingStrategy.EMPTY_TOKENIZER, strategy.getTokenizer(identifier))
        }
    }

    private fun leaf(type: IElementType): PsiElement {
        val leaves = leaves(type)
        assertFalse("no leaf of type " + type, leaves.isEmpty())
        return leaves[0]
    }

    private fun leaves(type: IElementType): List<PsiElement> {
        val result: MutableList<PsiElement> = ArrayList()
        for (element in PsiTreeUtil.findChildrenOfType(myFixture.getFile(), PsiElement::class.java)) {
            if (element.getNode() != null && element.getNode().getElementType() === type) {
                result.add(element)
            }
        }
        return result
    }
}
