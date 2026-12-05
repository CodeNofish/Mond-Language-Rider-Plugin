package cool.nofish.mondlanguage

import com.intellij.lang.folding.FoldingDescriptor
import com.intellij.psi.PsiFile
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertFalse
import org.junit.Test

class MondFoldingTest : LightPlatformCodeInsightFixture4TestCase() {
    @Test
    fun testBlockAndCommentFolding() {
        val file = myFixture.configureByText(
            MondFileType.INSTANCE,
            "fun f() {\n  var a = [1,\n 2];\n}\n/* first\n second */\n"
        )
        val descriptors: Array<FoldingDescriptor> = MondFoldingBuilder()
            .buildFoldRegions(file, file.getViewProvider().getDocument(), false)
        assertFalse(descriptors.size == 0)
    }
}
