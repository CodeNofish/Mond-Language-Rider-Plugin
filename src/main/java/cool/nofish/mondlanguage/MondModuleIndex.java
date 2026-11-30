package cool.nofish.mondlanguage;

import com.intellij.openapi.project.Project;
import com.intellij.openapi.util.Key;
import com.intellij.openapi.vfs.VirtualFile;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiManager;
import com.intellij.psi.util.CachedValue;
import com.intellij.psi.util.CachedValueProvider;
import com.intellij.psi.util.CachedValuesManager;
import com.intellij.psi.util.PsiModificationTracker;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.psi.MondDestructField;
import cool.nofish.mondlanguage.psi.MondExportStatement;
import cool.nofish.mondlanguage.psi.MondFromImportStatement;
import cool.nofish.mondlanguage.psi.MondImportBindings;
import cool.nofish.mondlanguage.psi.MondImportStatement;
import cool.nofish.mondlanguage.psi.MondModuleReference;
import cool.nofish.mondlanguage.psi.MondNamedBinding;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;

public final class MondModuleIndex {
    private static final Key<CachedValue<List<MondSymbol>>> EXPORTS_KEY = new Key<>("mond.exports");
    private static final Key<CachedValue<List<MondSymbol>>> IMPORTS_KEY = new Key<>("mond.imports");
    private static final Key<CachedValue<List<PsiFile>>> IMPORTERS_KEY = new Key<>("mond.importers");
    private static final int IMPORTERS_LIMIT = 50;

    private MondModuleIndex() {
    }

    @NotNull
    public static List<PsiFile> listModules(@NotNull PsiElement context) {
        Project project = context.getProject();
        MondProjectSettings settings = MondUtil.settings(project);
        List<VirtualFile> directories = new ArrayList<>();
        if (settings.isSearchBesideScript() && context.getContainingFile() != null) {
            VirtualFile source = context.getContainingFile().getOriginalFile().getVirtualFile();
            if (source != null && source.getParent() != null) directories.add(source.getParent());
        }
        for (String configured : settings.getSearchDirectories()) {
            VirtualFile directory = resolveDirectory(project, configured);
            if (directory != null && !directories.contains(directory)) directories.add(directory);
        }
        List<PsiFile> result = new ArrayList<>();
        Set<String> seen = new HashSet<>();
        for (VirtualFile directory : directories) {
            collectModules(directory, 0, project, seen, result);
        }
        return List.copyOf(result);
    }

    private static void collectModules(@NotNull VirtualFile directory, int depth, @NotNull Project project,
                                       @NotNull Set<String> seen, @NotNull List<PsiFile> result) {
        if (depth > 3) return;
        for (VirtualFile child : directory.getChildren()) {
            if (child.isDirectory()) {
                collectModules(child, depth + 1, project, seen, result);
            } else if (MondUtil.hasModuleExtension(child.getName()) && seen.add(child.getPath())) {
                PsiFile file = PsiManager.getInstance(project).findFile(child);
                if (file != null) result.add(file);
            }
        }
    }

    @NotNull
    public static String moduleName(@NotNull PsiElement element) {
        String text = element.getNode().getElementType() == MondTypes.MODULE_REFERENCE
                ? referenceText(element)
                : element.getText();
        return normalizeModuleName(text);
    }

    /** File name without the module extension, matching what completion and module references show. */
    @NotNull
    public static String baseName(@NotNull PsiFile file) {
        String name = normalizeModuleName(file.getName());
        int dot = name.lastIndexOf('.');
        return dot > 0 ? name.substring(0, dot) : name;
    }

    /**
     * Import text for a module: the bare base name when the module sits next to the current file or directly
     * inside a configured search directory, otherwise a quoted path relative to the current file. Matches the
     * rules described in {@code MondLanguageDocs/11_Modules.md}.
     */
    @NotNull
    public static String moduleReferenceFor(@NotNull PsiFile target, @Nullable PsiElement context) {
        String base = baseName(target);
        VirtualFile targetFile = target.getVirtualFile();
        if (context == null || targetFile == null) return base;
        PsiFile source = context.getContainingFile();
        if (source == null) return base;
        VirtualFile sourceFile = source.getOriginalFile().getVirtualFile();
        if (sourceFile == null) return base;
        VirtualFile sourceDirectory = sourceFile.getParent();
        VirtualFile targetDirectory = targetFile.getParent();
        if (sourceDirectory == null || targetDirectory == null) return base;
        if (sourceDirectory.equals(targetDirectory)) return base;

        Project project = context.getProject();
        for (String configured : MondUtil.settings(project).getSearchDirectories()) {
            VirtualFile directory = resolveDirectory(project, configured);
            if (directory != null && directory.equals(targetDirectory)) return base;
        }

        String relative = com.intellij.openapi.vfs.VfsUtilCore.getRelativePath(targetFile, sourceDirectory, '/');
        return relative == null ? base : '"' + relative + '"';
    }

    @NotNull
    public static List<PsiFile> resolveModule(@NotNull PsiElement context, @NotNull String rawName) {
        return resolveModule(context, rawName, MondUtil.settings(context.getProject()));
    }

    @NotNull
    public static List<PsiFile> resolveModule(@NotNull PsiElement context, @NotNull String rawName,
                                               @NotNull MondProjectSettings settings) {
        String name = normalizeModuleName(rawName).replace('\\', '/');
        if (name.isEmpty()) return List.of();

        Project project = context.getProject();
        List<VirtualFile> directories = new ArrayList<>();
        if (settings.isSearchBesideScript() && context.getContainingFile() != null) {
            VirtualFile source = context.getContainingFile().getOriginalFile().getVirtualFile();
            if (source != null && source.getParent() != null) directories.add(source.getParent());
        }
        for (String configured : settings.getSearchDirectories()) {
            VirtualFile directory = resolveDirectory(project, configured);
            if (directory != null && !directories.contains(directory)) directories.add(directory);
        }

        List<String> candidates = new ArrayList<>();
        if (MondUtil.hasModuleExtension(name)) {
            candidates.add(name);
        } else {
            candidates.add(name);
            candidates.add(name + ".mnd");
            candidates.add(name + ".mond");
        }

        List<PsiFile> result = new ArrayList<>();
        Set<String> canonicalPaths = new HashSet<>();
        for (VirtualFile directory : directories) {
            for (String candidate : candidates) {
                VirtualFile found = directory.findFileByRelativePath(candidate);
                if (found == null || !found.isValid() || found.isDirectory()) continue;
                if (!canonicalPaths.add(found.getPath())) continue;
                PsiFile file = PsiManager.getInstance(project).findFile(found);
                if (file != null) result.add(file);
            }
        }
        return List.copyOf(result);
    }

    @Nullable
    private static VirtualFile resolveDirectory(@NotNull Project project, @NotNull String path) {
        String normalized = path.trim().replace('\\', '/');
        if (normalized.isEmpty()) return null;
        String fullPath = normalized.startsWith("/") || normalized.matches("^[A-Za-z]:/.*")
                ? normalized
                : (project.getBasePath() == null ? normalized : project.getBasePath() + "/" + normalized);
        return com.intellij.openapi.vfs.LocalFileSystem.getInstance().findFileByPath(fullPath);
    }

    @NotNull
    public static List<MondSymbol> exportedSymbols(@NotNull PsiFile file) {
        return exportedSymbols(file, new HashSet<>());
    }

    @NotNull
    private static List<MondSymbol> exportedSymbols(@NotNull PsiFile file, @NotNull Set<PsiFile> visited) {
        if (!visited.add(file)) return List.of();
        return CachedValuesManager.getManager(file.getProject()).getCachedValue(file, EXPORTS_KEY, () -> {
            Map<String, MondSymbol> symbols = new LinkedHashMap<>();
            for (PsiElement declaration : MondUtil.declarationsInFile(file)) {
                MondSymbol.Kind kind = declarationKind(declaration);
                if (kind != MondSymbol.Kind.CONST && kind != MondSymbol.Kind.FUNCTION
                        && kind != MondSymbol.Kind.SEQ) continue;
                if (!MondUtil.isTopLevelDeclaration(declaration)) continue;
                if (isExportedDeclaration(declaration)) {
                    MondSymbol symbol = MondSymbol.of(declaration, kind, true);
                    symbols.putIfAbsent(symbol.name(), symbol);
                }
            }
            for (MondExportStatement statement : PsiTreeUtil.findChildrenOfType(file, MondExportStatement.class)) {
                if (statement.getModuleReference() == null || declarationIn(statement) != null) continue;
                for (PsiFile target : resolveModule(file, moduleName(statement.getModuleReference()))) {
                    for (MondSymbol symbol : exportedSymbols(target, visited)) {
                        symbols.putIfAbsent(symbol.name(), symbol);
                    }
                }
            }
            return CachedValueProvider.Result.create(List.copyOf(symbols.values()),
                    PsiModificationTracker.getInstance(file.getProject()),
                    MondUtil.settings(file.getProject()));
        }, false);
    }

    @NotNull
    public static List<MondSymbol> importBindings(@NotNull PsiFile file) {
        return CachedValuesManager.getManager(file.getProject()).getCachedValue(file, IMPORTS_KEY, () -> {
            List<MondSymbol> result = new ArrayList<>();
            for (MondImportStatement statement : PsiTreeUtil.findChildrenOfType(file, MondImportStatement.class)) {
                MondModuleReference reference = PsiTreeUtil.findChildOfType(statement, MondModuleReference.class);
                if (reference == null) continue;
                String name = moduleName(reference);
                String alias = aliasFor(reference, name);
                for (PsiFile module : resolveModule(file, name)) {
                    result.add(new MondSymbol(alias, MondSymbol.Kind.MODULE, reference, true, module));
                }
            }
            for (MondFromImportStatement statement : PsiTreeUtil.findChildrenOfType(file, MondFromImportStatement.class)) {
                MondModuleReference reference = PsiTreeUtil.findChildOfType(statement, MondModuleReference.class);
                MondImportBindings bindings = PsiTreeUtil.findChildOfType(statement, MondImportBindings.class);
                if (reference == null || bindings == null) continue;
                Map<String, MondSymbol> exported = new LinkedHashMap<>();
                for (PsiFile module : resolveModule(file, moduleName(reference))) {
                    for (MondSymbol symbol : exportedSymbols(module)) exported.putIfAbsent(symbol.name(), symbol);
                }
                for (MondDestructField field : bindings.getDestructFieldList()) {
                    List<MondNamedBinding> names = field.getNamedBindingList();
                    if (names.isEmpty()) continue;
                    String imported = names.get(0).getName();
                    if (imported == null) continue;
                    MondNamedBinding local = names.size() > 1 ? names.get(1) : names.get(0);
                    String localName = local.getName();
                    if (localName == null) continue;
                    MondSymbol target = exported.get(imported);
                    result.add(new MondSymbol(localName, MondSymbol.Kind.IMPORT_BINDING, local, true,
                            target == null ? null : target.declaration()));
                }
            }
            return CachedValueProvider.Result.create(List.copyOf(result),
                    PsiModificationTracker.getInstance(file.getProject()),
                    MondUtil.settings(file.getProject()));
        }, false);
    }

    /**
     * Modules that import the given module file, limited to the configured module search scope.
     * Used by line markers so that an exported declaration can navigate to its importers.
     */
    @NotNull
    public static List<PsiFile> importersOf(@NotNull PsiFile file) {
        if (file.getVirtualFile() == null) return List.of();
        return CachedValuesManager.getManager(file.getProject()).getCachedValue(file, IMPORTERS_KEY, () -> {
            List<PsiFile> result = new ArrayList<>();
            for (PsiFile candidate : listModules(file)) {
                if (candidate.getVirtualFile() == null || candidate.getVirtualFile().equals(file.getVirtualFile())) {
                    continue;
                }
                if (importsModule(candidate, file)) {
                    result.add(candidate);
                    if (result.size() >= IMPORTERS_LIMIT) break;
                }
            }
            return CachedValueProvider.Result.create(List.copyOf(result),
                    PsiModificationTracker.getInstance(file.getProject()),
                    MondUtil.settings(file.getProject()));
        }, false);
    }

    private static boolean importsModule(@NotNull PsiFile candidate, @NotNull PsiFile target) {
        VirtualFile targetFile = target.getVirtualFile();
        if (targetFile == null) return false;
        for (MondImportStatement statement : PsiTreeUtil.findChildrenOfType(candidate, MondImportStatement.class)) {
            MondModuleReference reference = statement.getModuleReference();
            if (reference != null && resolvesTo(candidate, reference, targetFile)) return true;
        }
        for (MondFromImportStatement statement :
                PsiTreeUtil.findChildrenOfType(candidate, MondFromImportStatement.class)) {
            MondModuleReference reference = PsiTreeUtil.findChildOfType(statement, MondModuleReference.class);
            if (reference != null && resolvesTo(candidate, reference, targetFile)) return true;
        }
        for (MondExportStatement statement : PsiTreeUtil.findChildrenOfType(candidate, MondExportStatement.class)) {
            MondModuleReference reference = statement.getModuleReference();
            if (reference == null || declarationIn(statement) != null) continue;
            if (resolvesTo(candidate, reference, targetFile)) return true;
        }
        return false;
    }

    private static boolean resolvesTo(@NotNull PsiFile candidate, @NotNull MondModuleReference reference,
                                      @NotNull VirtualFile targetFile) {
        for (PsiFile module : resolveModule(candidate, moduleName(reference))) {
            if (targetFile.equals(module.getVirtualFile())) return true;
        }
        return false;
    }

    @NotNull
    public static MondSymbol.Kind declarationKind(@NotNull PsiElement declaration) {
        var type = declaration.getNode().getElementType();
        if (type == MondTypes.VAR_BINDING) return MondSymbol.Kind.VAR;
        if (type == MondTypes.CONST_BINDING) return MondSymbol.Kind.CONST;
        if (type == MondTypes.FUNCTION_DECLARATION) return MondSymbol.Kind.FUNCTION;
        if (type == MondTypes.SEQ_DECLARATION) return MondSymbol.Kind.SEQ;
        if (type == MondTypes.UDO_DECLARATION) return MondSymbol.Kind.UDO;
        if (type == MondTypes.PARAMETER) return MondSymbol.Kind.PARAMETER;
        if (type == MondTypes.NAMED_BINDING) {
            if (isGlobalBinding(declaration)) return MondSymbol.Kind.GLOBAL;
            return isDestructuredBinding(declaration) ? MondSymbol.Kind.DESTRUCTURED_BINDING : MondSymbol.Kind.VAR;
        }
        return MondSymbol.Kind.VAR;
    }

    private static boolean isGlobalBinding(@NotNull PsiElement binding) {
        PsiElement parent = binding.getParent();
        return parent != null && parent.getNode().getElementType() == MondTypes.DECLARE_GLOBALS_STATEMENT;
    }

    private static boolean isDestructuredBinding(@NotNull PsiElement binding) {
        PsiElement parent = binding.getParent();
        if (parent == null) return false;
        var type = parent.getNode().getElementType();
        return type == MondTypes.DESTRUCT_FIELD || type == MondTypes.OBJECT_DESTRUCTURING
                || type == MondTypes.ARRAY_DESTRUCTURING || type == MondTypes.SWITCH_BINDING;
    }

    public static boolean isValidBoundName(@NotNull String name) {
        if (name.isEmpty() || !Character.isUpperCase(name.charAt(0))) return false;
        for (int i = 1; i < name.length(); i++) {
            char c = name.charAt(i);
            if (!Character.isLetterOrDigit(c) && c != '_') return false;
        }
        return true;
    }

    public static boolean isExportedDeclaration(@NotNull PsiElement declaration) {
        PsiElement current = declaration.getParent();
        while (current != null && !(current instanceof PsiFile)) {
            if (current.getNode().getElementType() == MondTypes.EXPORT_STATEMENT) return true;
            if (current.getNode().getElementType() == MondTypes.DECORATOR_STATEMENT) {
                for (PsiElement child : current.getChildren()) {
                    if (child.getNode().getElementType() == MondTypes.EXPORT) return true;
                }
            }
            current = current.getParent();
        }
        return false;
    }

    @Nullable
    private static PsiElement declarationIn(@NotNull MondExportStatement statement) {
        if (statement.getUdoDeclaration() != null) return statement.getUdoDeclaration();
        if (statement.getFunctionDeclaration() != null) return statement.getFunctionDeclaration();
        if (statement.getSeqDeclaration() != null) return statement.getSeqDeclaration();
        return statement.getConstDeclaration();
    }

    @NotNull
    private static String referenceText(@NotNull PsiElement reference) {
        for (PsiElement child : reference.getChildren()) {
            if (child.getNode().getElementType() == MondTypes.IDENTIFIER
                    || child.getNode().getElementType() == MondTypes.STRING) {
                return child.getText();
            }
        }
        return reference.getText();
    }

    @NotNull
    private static String aliasFor(@NotNull PsiElement reference, @NotNull String moduleName) {
        for (PsiElement child : reference.getChildren()) {
            if (child.getNode().getElementType() == MondTypes.IDENTIFIER) return child.getText();
        }
        String base = moduleName.substring(moduleName.lastIndexOf('/') + 1);
        int dot = base.lastIndexOf('.');
        return dot > 0 ? base.substring(0, dot) : base;
    }

    @NotNull
    public static String normalizeModuleName(@NotNull String raw) {
        String name = raw.trim().replace('\\', '/');
        if (name.length() >= 2) {
            char first = name.charAt(0);
            char last = name.charAt(name.length() - 1);
            if ((first == '"' && last == '"') || (first == '\'' && last == '\'')) {
                name = name.substring(1, name.length() - 1);
            }
        }
        return name;
    }
}
