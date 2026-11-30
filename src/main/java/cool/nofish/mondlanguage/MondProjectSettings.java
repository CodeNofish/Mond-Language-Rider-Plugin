package cool.nofish.mondlanguage;

import com.intellij.openapi.components.PersistentStateComponent;
import com.intellij.openapi.components.Service;
import com.intellij.openapi.components.State;
import com.intellij.openapi.components.Storage;
import com.intellij.openapi.project.Project;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.List;

@State(name = "MondProjectSettings", storages = @Storage("mond.xml"))
@Service(Service.Level.PROJECT)
public final class MondProjectSettings implements PersistentStateComponent<MondProjectSettings.State>,
        com.intellij.openapi.util.ModificationTracker {
    private State state = new State();

    public static MondProjectSettings getInstance(@NotNull Project project) {
        return project.getService(MondProjectSettings.class);
    }

    @Override
    public State getState() {
        return state;
    }

    @Override
    public void loadState(@NotNull State state) {
        this.state = state == null ? new State() : state;
        this.state.normalize();
    }

    @NotNull
    public List<String> getSearchDirectories() {
        return List.copyOf(state.searchDirectories);
    }

    public void setSearchDirectories(@NotNull List<String> directories) {
        state.searchDirectories = new ArrayList<>(directories);
        state.normalize();
        state.modificationStamp++;
    }

    public boolean isSearchBesideScript() {
        return state.searchBesideScript;
    }

    public void setSearchBesideScript(boolean value) {
        state.searchBesideScript = value;
        state.modificationStamp++;
    }

    public boolean isUseImplicitGlobals() {
        return state.useImplicitGlobals;
    }

    public void setUseImplicitGlobals(boolean value) {
        state.useImplicitGlobals = value;
        state.modificationStamp++;
    }

    public boolean isAutoImportEnabled() {
        return state.autoImportEnabled;
    }

    public void setAutoImportEnabled(boolean value) {
        state.autoImportEnabled = value;
        state.modificationStamp++;
    }

    public boolean isMakeRootDeclarationsGlobal() {
        return state.makeRootDeclarationsGlobal;
    }

    public void setMakeRootDeclarationsGlobal(boolean value) {
        state.makeRootDeclarationsGlobal = value;
        state.modificationStamp++;
    }

    @NotNull
    public List<String> getProvidedGlobals() {
        return List.copyOf(state.providedGlobals);
    }

    public void setProvidedGlobals(@NotNull List<String> names) {
        state.providedGlobals = new ArrayList<>(names);
        state.normalize();
        state.modificationStamp++;
    }

    public long getModificationStamp() {
        return state.modificationStamp;
    }

    @Override
    public long getModificationCount() {
        return state.modificationStamp;
    }

    public static final class State {
        public List<String> searchDirectories = new ArrayList<>(List.of("."));
        public boolean searchBesideScript = true;
        public boolean useImplicitGlobals = false;
        public boolean makeRootDeclarationsGlobal = false;
        public boolean autoImportEnabled = true;
        public List<String> providedGlobals = new ArrayList<>();
        public long modificationStamp = 0;

        void normalize() {
            if (searchDirectories == null || searchDirectories.isEmpty()) {
                searchDirectories = new ArrayList<>(List.of("."));
            }
            if (providedGlobals == null) providedGlobals = new ArrayList<>();
            searchDirectories.removeIf(entry -> entry == null || entry.isBlank());
            providedGlobals.removeIf(entry -> entry == null || entry.isBlank());
        }
    }
}
