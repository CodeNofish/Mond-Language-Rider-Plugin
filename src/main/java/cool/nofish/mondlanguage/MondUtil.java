package cool.nofish.mondlanguage;

import com.intellij.openapi.project.Project;
import com.intellij.openapi.util.Key;
import com.intellij.openapi.vfs.VirtualFile;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiManager;
import com.intellij.psi.PsiNameIdentifierOwner;
import com.intellij.psi.search.FileTypeIndex;
import com.intellij.psi.search.GlobalSearchScope;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.util.CachedValue;
import com.intellij.psi.util.CachedValueProvider;
import com.intellij.psi.util.CachedValuesManager;
import com.intellij.psi.util.PsiModificationTracker;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.completion.MondLibrarySymbols;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.Collections;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Locale;
import java.util.Objects;
import java.util.Set;

public final class MondUtil {
    private static final Key<CachedValue<List<PsiElement>>> DECLARATIONS_KEY = new Key<>("mond.declarations");
    private static final List<String> MODULE_EXTENSIONS = MondFileType.EXTENSIONS.stream()
            .map(extension -> "." + extension)
            .toList();

    private static final Set<IElementType> DECLARATION_TYPES = Set.of(
            MondTypes.VAR_BINDING,
            MondTypes.CONST_BINDING,
            MondTypes.FUNCTION_DECLARATION,
            MondTypes.SEQ_DECLARATION,
            MondTypes.UDO_DECLARATION,
            MondTypes.SWITCH_BINDING,
            MondTypes.PARAMETER,
            MondTypes.NAMED_BINDING
    );

    private static final Set<String> KEYWORDS = Set.of(
            "var", "const", "fun", "return", "seq", "yield", "if", "else", "for", "foreach", "in",
            "while", "do", "break", "continue", "switch", "case", "default", "debugger", "global",
            "undefined", "null", "true", "false", "NaN", "Infinity", "import", "from", "export",
            "__declare_globals"
    );

    private static final Set<String> CONSTANTS = Set.of(
            "global", "undefined", "null", "true", "false", "NaN", "Infinity"
    );

    private static final List<String> BUILTINS = List.of(
            "getType", "toString", "serialize", "getPrototype", "isNaN", "charAt", "charCodeAt",
            "contains", "endsWith", "indexOf", "insert", "lastIndexOf", "normalize", "replace",
            "split", "startsWith", "substring", "toUpper", "toLower", "trim", "format",
            "getEnumerator", "add", "clear", "remove", "removeAt", "sort", "sortDescending",
            "containsKey", "containsValue", "get", "setPrototype", "lock", "setPrototypeAndLock",
            "getName", "require", "proxyCreate", "error", "try", "parseFloat", "parseInt", "parseHex",
            "toNumber", "fromNumber", "convertFromUtf32", "convertToUtf32", "getNumericValue",
            "getUnicodeCategory", "isControl", "isDigit", "isHighSurrogate", "isLetter",
            "isLetterOrDigit", "isLower", "isLowSurrogate", "isNumber", "isPunctuation",
            "isSeparator", "isSurrogate", "isSurrogatePair", "isSymbol", "isUpper", "isWhiteSpace",
            "abs", "acos", "asin", "atan", "atan2", "ceiling", "clamp", "cos", "cosh", "exp",
            "floor", "log", "log10", "max", "min", "pow", "round", "sign", "sin", "sinh", "sqrt",
            "tan", "tanh", "truncate", "PI", "E", "Random", "next", "nextDouble", "print",
            "printLn", "readLn", "deserialize", "start", "run", "runToCompletion", "delay",
            "whenAll", "whenAny", "Task", "TaskCompletionSource", "CancellationTokenSource",
            "CancellationToken", "getTask", "setCanceled", "setException", "setResult",
            "isCancellationRequested", "getToken", "cancel", "cancelAfter", "register",
            "throwIfCancellationRequested",
            "Char", "Math", "Json", "Async"
    );

    private MondUtil() {
    }

    public static boolean isDeclaration(@NotNull PsiElement element) {
        return DECLARATION_TYPES.contains(element.getNode().getElementType())
                && !isImportSourceName(element)
                && !isImportBindingName(element);
    }

    public static boolean isImportBindingName(@NotNull PsiElement element) {
        PsiElement parent = element.getParent();
        if (parent == null || parent.getNode().getElementType() != MondTypes.DESTRUCT_FIELD) return false;
        PsiElement grandParent = parent.getParent();
        return grandParent != null && grandParent.getNode().getElementType() == MondTypes.IMPORT_BINDINGS;
    }

    public static boolean isDeclarationName(@NotNull PsiElement identifier) {
        PsiElement parent = identifier.getParent();
        return parent != null && isDeclaration(parent);
    }

    public static boolean isMemberAccess(@NotNull PsiElement element) {
        PsiElement previous = PsiTreeUtil.prevVisibleLeaf(element);
        return previous != null && previous.getNode().getElementType() == MondTypes.DOT;
    }

    public static boolean isModuleName(@NotNull PsiElement element) {
        PsiElement parent = element.getParent();
        return parent != null && parent.getNode().getElementType() == MondTypes.MODULE_REFERENCE;
    }

    public static boolean isObjectKey(@NotNull PsiElement identifier) {
        PsiElement parent = identifier.getParent();
        PsiElement next = PsiTreeUtil.nextVisibleLeaf(identifier);
        if (parent == null) return false;
        var type = parent.getNode().getElementType();
        if (type == MondTypes.OBJECT_ENTRY) return true;
        return type == MondTypes.OBJECT_INITIALIZER
                && next != null && next.getNode().getElementType() == MondTypes.COLON;
    }

    public static boolean isImportSourceName(@NotNull PsiElement element) {
        PsiElement parent = element.getParent();
        if (parent == null || parent.getNode().getElementType() != MondTypes.DESTRUCT_FIELD) return false;
        PsiElement first = null;
        boolean colonSeen = false;
        for (PsiElement child : parent.getChildren()) {
            IElementType type = child.getNode().getElementType();
            if (type == MondTypes.NAMED_BINDING && first == null && !colonSeen) first = child;
            if (type == MondTypes.COLON) colonSeen = true;
        }
        return colonSeen && element == first;
    }

    public static boolean isRequireArgument(@NotNull PsiElement element) {
        PsiElement previous = PsiTreeUtil.prevVisibleLeaf(element);
        if (previous == null || previous.getNode().getElementType() != MondTypes.LPAREN) return false;
        PsiElement callee = PsiTreeUtil.prevVisibleLeaf(previous);
        return callee != null && callee.getNode().getElementType() == MondTypes.IDENTIFIER
                && "require".equals(callee.getText());
    }

    public static boolean isTopLevelDeclaration(@NotNull PsiElement element) {
        PsiElement current = element;
        while (current != null && !(current instanceof PsiFile)) {
            PsiElement parent = current.getParent();
            if (parent instanceof PsiFile) return true;
            current = parent;
        }
        return false;
    }

    @Nullable
    public static String nameOf(@Nullable PsiElement element) {
        if (element instanceof PsiNameIdentifierOwner owner) {
            return owner.getName();
        }
        return null;
    }

    @NotNull
    public static List<PsiElement> declarationsInFile(@NotNull PsiFile file) {
        CachedValuesManager manager = CachedValuesManager.getManager(file.getProject());
        return manager.getCachedValue(file, DECLARATIONS_KEY, () -> {
            List<PsiElement> result = new ArrayList<>();
            for (PsiElement element : PsiTreeUtil.findChildrenOfType(file, PsiElement.class)) {
                if (isDeclaration(element) && nameOf(element) != null) {
                    result.add(element);
                }
            }
            return CachedValueProvider.Result.create(
                    result, PsiModificationTracker.getInstance(file.getProject()));
        }, false);
    }

    @NotNull
    public static List<PsiElement> findDeclarations(@NotNull PsiElement context, @NotNull String name) {
        return MondScopeResolver.resolve(context, name).stream()
                .map(MondSymbol::declaration)
                .filter(Objects::nonNull)
                .toList();
    }

    @NotNull
    public static List<PsiElement> findDeclarations(@NotNull Project project, @NotNull String name) {
        List<PsiElement> result = new ArrayList<>();
        for (VirtualFile virtualFile : FileTypeIndex.getFiles(MondFileType.INSTANCE,
                GlobalSearchScope.allScope(project))) {
            PsiFile file = PsiManager.getInstance(project).findFile(virtualFile);
            if (file == null) continue;
            for (PsiElement declaration : declarationsInFile(file)) {
                if (name.equals(nameOf(declaration))) result.add(declaration);
            }
        }
        return result;
    }

    @Nullable
    public static PsiFile resolveModule(@NotNull Project project, @NotNull String moduleName) {
        List<PsiFile> files = findModuleFiles(project, moduleName);
        return files.isEmpty() ? null : files.get(0);
    }

    @Nullable
    public static PsiFile resolveModule(@NotNull PsiElement context, @NotNull String moduleName) {
        List<PsiFile> files = MondModuleIndex.resolveModule(context, moduleName);
        return files.isEmpty() ? null : files.get(0);
    }

    @NotNull
    public static List<PsiFile> findModuleFiles(@NotNull Project project, @NotNull String moduleName) {
        String name = moduleName.trim().replace('\\', '/');
        if (name.length() >= 2) {
            char first = name.charAt(0);
            char last = name.charAt(name.length() - 1);
            if ((first == '"' && last == '"') || (first == '\'' && last == '\'')) {
                name = name.substring(1, name.length() - 1);
            }
        }
        if (name.isEmpty()) return Collections.emptyList();

        List<String> candidates = hasModuleExtension(name)
                ? List.of(name)
                : List.of(name, name + ".mnd", name + ".mond");

        List<PsiFile> result = new ArrayList<>();
        Set<String> seen = new LinkedHashSet<>();
        for (String configured : settings(project).getSearchDirectories()) {
            String normalized = configured.trim().replace('\\', '/');
            if (normalized.isEmpty()) continue;
            String fullPath = normalized.startsWith("/") || normalized.matches("^[A-Za-z]:/.*")
                    ? normalized
                    : (project.getBasePath() == null ? normalized : project.getBasePath() + "/" + normalized);
            VirtualFile directory = com.intellij.openapi.vfs.LocalFileSystem.getInstance().findFileByPath(fullPath);
            if (directory == null) continue;
            for (String candidate : candidates) {
                VirtualFile found = directory.findFileByRelativePath(candidate);
                if (found == null || !found.isValid() || found.isDirectory()) continue;
                if (!seen.add(found.getPath())) continue;
                PsiFile file = PsiManager.getInstance(project).findFile(found);
                if (file != null) result.add(file);
            }
        }
        return List.copyOf(result);
    }

    public static boolean hasModuleExtension(@NotNull String fileName) {
        String lowerCase = fileName.toLowerCase(Locale.ROOT);
        for (String extension : MODULE_EXTENSIONS) {
            if (lowerCase.endsWith(extension)) return true;
        }
        return false;
    }

    @NotNull
    public static String moduleFileName(@NotNull String moduleName) {
        String name = moduleName.trim();
        return hasModuleExtension(name) ? name : name + "." + MondFileType.DEFAULT_EXTENSION;
    }

    @NotNull
    public static Set<String> keywords() {
        return KEYWORDS;
    }

    @NotNull
    public static Set<String> constants() {
        return CONSTANTS;
    }

    @NotNull
    public static List<String> builtins() {
        return BUILTINS;
    }

    @NotNull
    public static List<String> builtins(@NotNull Project project) {
        LinkedHashSet<String> result = new LinkedHashSet<>(BUILTINS);
        result.addAll(settings(project).getProvidedGlobals());
        return List.copyOf(result);
    }

    /**
     * Whether a symbol can be invoked. Used to keep keyword noise out of decorator positions and to order
     * call-argument candidates.
     */
    public static boolean isCallable(@NotNull MondSymbol symbol) {
        return switch (symbol.kind()) {
            case FUNCTION, SEQ, UDO -> true;
            case BUILTIN -> MondLibrarySymbols.isCallableBuiltin(symbol.name());
            case IMPORT_BINDING -> isFunctionDeclaration(symbol.target());
            default -> false;
        };
    }

    private static boolean isFunctionDeclaration(@Nullable PsiElement element) {
        if (element == null || element.getNode() == null) return false;
        var type = element.getNode().getElementType();
        return type == MondTypes.FUNCTION_DECLARATION
                || type == MondTypes.SEQ_DECLARATION
                || type == MondTypes.UDO_DECLARATION;
    }

    @NotNull
    public static MondProjectSettings settings(@NotNull Project project) {
        return MondProjectSettings.getInstance(project);
    }

    /**
     * Names offered by the general completion context. Built from the same tables the contributor uses so a
     * new source never has to be registered twice.
     */
    @NotNull
    public static Set<String> allCompletionNames(@NotNull PsiFile file) {
        Set<String> result = new LinkedHashSet<>();
        result.addAll(KEYWORDS);
        result.addAll(CONSTANTS);
        result.addAll(builtins(file.getProject()));
        result.addAll(MondLibrarySymbols.namespaceNames());
        for (PsiElement declaration : declarationsInFile(file)) {
            String name = nameOf(declaration);
            if (name != null) result.add(name);
        }
        return result;
    }
}
