package cool.nofish.mondlanguage

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class MondProjectSettingsTest : LightPlatformCodeInsightFixture4TestCase() {
    override fun tearDown() {
        val settings = MondProjectSettings.getInstance(getProject())
        settings.setSearchDirectories(listOf("."))
        settings.setSearchBesideScript(true)
        settings.setUseImplicitGlobals(false)
        settings.setMakeRootDeclarationsGlobal(false)
        settings.setProvidedGlobals(emptyList<String>())
        settings.setAutoImportEnabled(true)
        super.tearDown()
    }

    @Test
    fun testSettingsRoundTrip() {
        val settings = MondProjectSettings.getInstance(getProject())
        val before = settings.getModificationStamp()

        settings.setSearchDirectories(listOf("scripts", "lib"))
        settings.setSearchBesideScript(false)
        settings.setUseImplicitGlobals(true)
        settings.setMakeRootDeclarationsGlobal(true)
        settings.setProvidedGlobals(listOf("CustomHost", "UnityLog"))
        settings.setAutoImportEnabled(false)

        assertEquals(listOf("scripts", "lib"), settings.getSearchDirectories())
        assertFalse(settings.isSearchBesideScript())
        assertTrue(settings.isUseImplicitGlobals())
        assertTrue(settings.isMakeRootDeclarationsGlobal())
        assertFalse(settings.isAutoImportEnabled())
        assertEquals(listOf("CustomHost", "UnityLog"), settings.getProvidedGlobals())
        assertTrue(settings.getModificationStamp() > before)

        val state = settings.getState()
        assertEquals(listOf("scripts", "lib"), state.searchDirectories)
        assertEquals(listOf("CustomHost", "UnityLog"), state.providedGlobals)
    }

    @Test
    fun testAutoImportEnabledByDefault() {
        assertTrue(MondProjectSettings.getInstance(getProject()).isAutoImportEnabled())
    }

    @Test
    fun testProvidedGlobalsParticipateInCompletionNames() {
        val settings = MondProjectSettings.getInstance(getProject())
        settings.setProvidedGlobals(listOf("CustomHost"))
        myFixture.configureByText("Names.mnd", "var used = 1; print(used);\n")

        assertTrue(MondUtil.builtins(getProject()).contains("CustomHost"))
        assertTrue(MondUtil.allCompletionNames(myFixture.getFile()).contains("CustomHost"))
    }
}
