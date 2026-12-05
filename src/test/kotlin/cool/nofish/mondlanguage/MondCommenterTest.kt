package cool.nofish.mondlanguage

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Test

class MondCommenterTest : LightPlatformCodeInsightFixture4TestCase() {
    @Test
    fun testCommenterConfiguration() {
        val commenter = MondCommenter()
        assertEquals("//", commenter.getLineCommentPrefix())
        assertEquals("/*", commenter.getBlockCommentPrefix())
        assertEquals("*/", commenter.getBlockCommentSuffix())
        assertNotNull(commenter.getLineCommentPrefix())
    }
}
