package cool.nofish.mondlanguage;

import com.intellij.testFramework.fixtures.LightPlatformCodeInsightFixture4TestCase;
import org.junit.Test;

import java.util.List;

public class MondProjectSettingsTest extends LightPlatformCodeInsightFixture4TestCase {
    @Override
    protected void tearDown() throws Exception {
        MondProjectSettings settings = MondProjectSettings.getInstance(getProject());
        settings.setSearchDirectories(List.of("."));
        settings.setSearchBesideScript(true);
        settings.setUseImplicitGlobals(false);
        settings.setMakeRootDeclarationsGlobal(false);
        settings.setProvidedGlobals(List.of());
        settings.setAutoImportEnabled(true);
        super.tearDown();
    }

    @Test
    public void testSettingsRoundTrip() {
        MondProjectSettings settings = MondProjectSettings.getInstance(getProject());
        long before = settings.getModificationStamp();

        settings.setSearchDirectories(List.of("scripts", "lib"));
        settings.setSearchBesideScript(false);
        settings.setUseImplicitGlobals(true);
        settings.setMakeRootDeclarationsGlobal(true);
        settings.setProvidedGlobals(List.of("CustomHost", "UnityLog"));
        settings.setAutoImportEnabled(false);

        assertEquals(List.of("scripts", "lib"), settings.getSearchDirectories());
        assertFalse(settings.isSearchBesideScript());
        assertTrue(settings.isUseImplicitGlobals());
        assertTrue(settings.isMakeRootDeclarationsGlobal());
        assertFalse(settings.isAutoImportEnabled());
        assertEquals(List.of("CustomHost", "UnityLog"), settings.getProvidedGlobals());
        assertTrue(settings.getModificationStamp() > before);

        MondProjectSettings.State state = settings.getState();
        assertEquals(List.of("scripts", "lib"), state.searchDirectories);
        assertEquals(List.of("CustomHost", "UnityLog"), state.providedGlobals);
    }

    @Test
    public void testAutoImportEnabledByDefault() {
        assertTrue(MondProjectSettings.getInstance(getProject()).isAutoImportEnabled());
    }

    @Test
    public void testProvidedGlobalsParticipateInCompletionNames() {
        MondProjectSettings settings = MondProjectSettings.getInstance(getProject());
        settings.setProvidedGlobals(List.of("CustomHost"));
        myFixture.configureByText("Names.mnd", "var used = 1; print(used);\n");

        assertTrue(MondUtil.builtins(getProject()).contains("CustomHost"));
        assertTrue(MondUtil.allCompletionNames(myFixture.getFile()).contains("CustomHost"));
    }
}
