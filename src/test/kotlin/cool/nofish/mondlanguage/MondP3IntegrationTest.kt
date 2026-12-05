package cool.nofish.mondlanguage

import com.intellij.psi.PsiFile
import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase
import cool.nofish.mondlanguage.runtime.MondRuntimeSettings
import cool.nofish.mondlanguage.unity.MondUnitySupport
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MondP3IntegrationTest : LightPlatformCodeInsightFixture4TestCase() {

    @Test
    fun testRuntimeSettingsDefaultsAndPortRange() {
        val settings = MondRuntimeSettings.getInstance(project)
        val originalPort = settings.getDebuggerPort()
        try {
            assertEquals(1597, settings.getDebuggerPort())
            assertTrue(settings.isUnityIntegrationEnabled())
            settings.setDebuggerPort(0)
            assertEquals(1, settings.getDebuggerPort())
            settings.setDebuggerPort(70000)
            assertEquals(65535, settings.getDebuggerPort())
        } finally {
            settings.setDebuggerPort(originalPort)
        }
    }

    @Test
    fun testUnityAssetsArePartOfModuleResolution() {
        myFixture.addFileToProject("ProjectSettings/ProjectVersion.txt", "2022.3.62f3c1")
        val module = myFixture.addFileToProject("Assets/Scripts/Demo.mnd", "export fun demo() -> 1;\n")
        assertTrue(MondUnitySupport.isUnityProject(project))

        val context = module.findElementAt(0) ?: return
        assertTrue(MondModuleIndex.resolveModule(context, "Demo").contains(module))
        assertTrue(MondModuleIndex.listModules(context).contains(module))
    }

    @Test
    fun testHostBindingResolvesToMondFunction() {
        val module = myFixture.addFileToProject("Util.mnd", "export fun add(x) -> x + 1;\n")
        val host = myFixture.configureByText(
            "Host.java",
            "class Host { void bind() { state[\"ad<caret>d\"]; } }\n"
        )
        val target = host.findReferenceAt(myFixture.editor.caretModel.offset)?.resolve()
        assertNotNull(target)
        assertTrue(target!!.containingFile == module)
        assertEquals("add", MondUtil.nameOf(target))
    }
}
