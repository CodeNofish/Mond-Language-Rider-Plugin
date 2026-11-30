package cool.nofish.mondlanguage.completion;

import org.jetbrains.annotations.NotNull;

import java.util.LinkedHashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;

/**
 * Built-in library knowledge, transcribed from {@code MondLanguageDocs/20_Metamethods.md}
 * and the library pages {@code 24_Parse-Library.md} ... {@code 31_Async-Library.md}.
 *
 * <p>The documentation is not shipped with the plugin, so the tables have to be static. Keep every
 * entry traceable to a doc heading; do not add names that the Mond runtime does not export.
 */
public final class MondLibrarySymbols {
    /** Value categories used to offer the members documented in {@code 14_Value-Functions.md} ... {@code 19_Function-Functions.md}. */
    public enum ValueKind { ANY, NUMBER, BOOL, STRING, ARRAY, OBJECT, FUNCTION, UNKNOWN }

    private static final Map<String, List<String>> NAMESPACES = new java.util.LinkedHashMap<>();

    static {
        NAMESPACES.put("Math", List.of(
                "abs", "acos", "asin", "atan", "atan2", "ceiling", "clamp", "cos", "cosh", "exp",
                "floor", "log", "log10", "max", "min", "pow", "round", "sign", "sin", "sinh",
                "sqrt", "tan", "tanh", "truncate", "PI", "E"));
        NAMESPACES.put("Random", List.of("next", "nextDouble"));
        NAMESPACES.put("Json", List.of("serialize", "deserialize"));
        NAMESPACES.put("Char", List.of(
                "toNumber", "fromNumber", "convertFromUtf32", "convertToUtf32", "getNumericValue",
                "getUnicodeCategory", "isControl", "isDigit", "isHighSurrogate", "isLetter",
                "isLetterOrDigit", "isLower", "isLowSurrogate", "isNumber", "isPunctuation",
                "isSeparator", "isSurrogate", "isSurrogatePair", "isSymbol", "isUpper", "isWhiteSpace"));
        NAMESPACES.put("Async", List.of("start", "run", "runToCompletion"));
        NAMESPACES.put("Task", List.of("delay", "whenAll", "whenAny"));
        NAMESPACES.put("TaskCompletionSource", List.of("getTask", "setCanceled", "setException", "setResult"));
        NAMESPACES.put("CancellationTokenSource",
                List.of("isCancellationRequested", "getToken", "cancel", "cancelAfter"));
        NAMESPACES.put("CancellationToken",
                List.of("isCancellationRequested", "register", "throwIfCancellationRequested"));
    }

    /** Namespaces that are also callable constructors, see {@code 27_Random-Library.md} and {@code 31_Async-Library.md}. */
    private static final Set<String> CALLABLE_NAMESPACES = Set.of(
            "Random", "TaskCompletionSource", "CancellationTokenSource", "CancellationToken");

    /** {@code 20_Metamethods.md}, in documentation order. */
    private static final List<String> META_METHODS = List.of(
            "__call", "__eq", "__gt", "__gte", "__lt", "__lte", "__in",
            "__add", "__sub", "__mul", "__div", "__mod", "__pow", "__neg",
            "__and", "__or", "__xor", "__lshift", "__rshift", "__not", "__slice",
            "__number", "__bool", "__string", "__serialize", "__hash");

    /** {@code 14_Value-Functions.md}: defined for every value. */
    private static final List<String> ANY_MEMBERS = List.of("getType", "toString", "serialize", "getPrototype");

    private static final Map<ValueKind, List<String>> VALUE_MEMBERS = Map.of(
            ValueKind.NUMBER, List.of("isNaN"),
            ValueKind.BOOL, List.of(),
            ValueKind.STRING, List.of(
                    "charAt", "charCodeAt", "contains", "endsWith", "indexOf", "insert", "lastIndexOf",
                    "normalize", "replace", "split", "startsWith", "substring", "toUpper", "toLower",
                    "trim", "length", "format", "getEnumerator"),
            ValueKind.ARRAY, List.of(
                    "add", "clear", "contains", "indexOf", "insert", "lastIndexOf", "remove", "removeAt",
                    "sort", "sortDescending", "length", "getEnumerator"),
            ValueKind.OBJECT, List.of(
                    "add", "clear", "containsKey", "containsValue", "get", "remove", "length",
                    "getEnumerator", "setPrototype", "lock", "setPrototypeAndLock"),
            ValueKind.FUNCTION, List.of("getName")
    );

    private MondLibrarySymbols() {
    }

    @NotNull
    public static Set<String> namespaceNames() {
        return NAMESPACES.keySet();
    }

    public static boolean isNamespace(@NotNull String name) {
        return NAMESPACES.containsKey(name);
    }

    @NotNull
    public static List<String> namespaceMembers(@NotNull String namespace) {
        return NAMESPACES.getOrDefault(namespace, List.of());
    }

    /** Namespace names that can also be invoked as constructors, e.g. {@code Random(seed)}. */
    public static boolean isCallableNamespace(@NotNull String name) {
        return CALLABLE_NAMESPACES.contains(name);
    }

    @NotNull
    public static List<String> metaMethods() {
        return META_METHODS;
    }

    public static boolean isMetaMethod(@NotNull String name) {
        return META_METHODS.contains(name);
    }

    /** Members that every value exposes, regardless of its kind. */
    @NotNull
    public static List<String> anyMembers() {
        return ANY_MEMBERS;
    }

    /** Members documented for {@code kind} only. */
    @NotNull
    public static List<String> valueMembers(@NotNull ValueKind kind) {
        return VALUE_MEMBERS.getOrDefault(kind, List.of());
    }

    /** Union of the universal members and the members of {@code kind}, de-duplicated. */
    @NotNull
    public static List<String> allMembers(@NotNull ValueKind kind) {
        Set<String> result = new LinkedHashSet<>(ANY_MEMBERS);
        result.addAll(valueMembers(kind));
        return List.copyOf(result);
    }

    /**
     * Whether a name from the built-in list is a function rather than a constant, a namespace object or a
     * value-only member such as {@code PI}.
     */
    public static boolean isCallableBuiltin(@NotNull String name) {
        if (NAMESPACES.containsKey(name)) return CALLABLE_NAMESPACES.contains(name);
        if ("PI".equals(name) || "E".equals(name)) return false;
        return !NAME_CONSTANTS.contains(name);
    }

    private static final Set<String> NAME_CONSTANTS = Set.of(
            "global", "undefined", "null", "true", "false", "NaN", "Infinity");
}
