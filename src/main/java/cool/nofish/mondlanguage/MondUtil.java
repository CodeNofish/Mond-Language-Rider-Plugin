package cool.nofish.mondlanguage;

import com.intellij.openapi.project.Project;
import com.intellij.openapi.util.Key;
import com.intellij.openapi.util.text.StringUtil;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiManager;
import com.intellij.psi.PsiNameIdentifierOwner;
import com.intellij.psi.search.FilenameIndex;
import com.intellij.psi.search.GlobalSearchScope;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.util.CachedValue;
import com.intellij.psi.util.CachedValueProvider;
import com.intellij.psi.util.CachedValuesManager;
import com.intellij.psi.util.PsiModificationTracker;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.Collections;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Locale;
import java.util.Set;

public final class MondUtil {
    private static final Key<CachedValue<List<PsiElement>>> DECLARATIONS_KEY = new Key<>("mond.declarations");

    private static final Set<IElementType> DECLARATION_TYPES = Set.of(
            MondTypes.VAR_BINDING,
            MondTypes.CONST_BINDING,
            MondTypes.FUNCTION_DECLARATION,
            MondTypes.SEQ_DECLARATION,
            MondTypes.UDO_DECLARATION,
            MondTypes.PARAMETER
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
            "throwIfCancellationRequested"
    );

    private MondUtil() {
    }

    public static boolean isDeclaration(@NotNull PsiElement element) {
        return DECLARATION_TYPES.contains(element.getNode().getElementType());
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
                    result, PsiModificationTracker.getInstance(file.getProject()).getModificationCount());
        }, false);
    }

    @NotNull
    public static List<PsiElement> findDeclarations(@NotNull PsiElement context, @NotNull String name) {
        List<PsiElement> result = new ArrayList<>();
        PsiFile file = context.getContainingFile();
        if (file != null) {
            for (PsiElement declaration : declarationsInFile(file)) {
                if (name.equals(nameOf(declaration))) result.add(declaration);
            }
        }
        return result;
    }

    @NotNull
    public static List<PsiElement> findDeclarations(@NotNull Project project, @NotNull String name) {
        List<PsiElement> result = new ArrayList<>();
        for (PsiFile file : findModuleFiles(project, "")) {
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

    @NotNull
    public static List<PsiFile> findModuleFiles(@NotNull Project project, @NotNull String moduleName) {
        String normalized = moduleName.trim().replace('\\', '/');
        if (normalized.contains("/")) {
            normalized = normalized.substring(normalized.lastIndexOf('/') + 1);
        }
        if (normalized.startsWith("\"") && normalized.endsWith("\"")) {
            normalized = normalized.substring(1, normalized.length() - 1);
        }
        String fileName = normalized.endsWith(".mnd") ? normalized : normalized + ".mnd";
        if (fileName.isEmpty() || fileName.equals(".mnd")) return Collections.emptyList();

        GlobalSearchScope scope = GlobalSearchScope.allScope(project);
        PsiFile[] files = FilenameIndex.getFilesByName(project, fileName, scope);
        List<PsiFile> result = new ArrayList<>(Arrays.asList(files));
        if (result.isEmpty() && StringUtil.isNotEmpty(fileName)) {
            result.addAll(Arrays.asList(FilenameIndex.getFilesByName(
                    project, fileName.toLowerCase(Locale.ROOT), scope)));
        }
        return result;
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
    public static Set<String> allCompletionNames(@NotNull PsiFile file) {
        Set<String> result = new LinkedHashSet<>();
        result.addAll(KEYWORDS);
        result.addAll(BUILTINS);
        for (PsiElement declaration : declarationsInFile(file)) {
            String name = nameOf(declaration);
            if (name != null) result.add(name);
        }
        return result;
    }
}
