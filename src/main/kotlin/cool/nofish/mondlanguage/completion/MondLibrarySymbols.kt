package cool.nofish.mondlanguage.completion

/**
 * Built-in library knowledge, transcribed from `MondLanguageDocs/20_Metamethods.md`
 * and the library pages `24_Parse-Library.md` ... `31_Async-Library.md`.
 *
 * <p>The documentation is not shipped with the plugin, so the tables have to be static. Keep every
 * entry traceable to a doc heading; do not add names that the Mond runtime does not export.
 */
object MondLibrarySymbols {
    /** Value categories used to offer the members documented in `14_Value-Functions.md` ... `19_Function-Functions.md`. */
    enum class ValueKind { ANY, NUMBER, BOOL, STRING, ARRAY, OBJECT, FUNCTION, UNKNOWN }

    private val NAMESPACES: LinkedHashMap<String, List<String>> = linkedMapOf(
        "Math" to listOf(
            "abs", "acos", "asin", "atan", "atan2", "ceiling", "clamp", "cos", "cosh", "exp",
            "floor", "log", "log10", "max", "min", "pow", "round", "sign", "sin", "sinh",
            "sqrt", "tan", "tanh", "truncate", "PI", "E"),
        "Random" to listOf("next", "nextDouble"),
        "Json" to listOf("serialize", "deserialize"),
        "Char" to listOf(
            "toNumber", "fromNumber", "convertFromUtf32", "convertToUtf32", "getNumericValue",
            "getUnicodeCategory", "isControl", "isDigit", "isHighSurrogate", "isLetter",
            "isLetterOrDigit", "isLower", "isLowSurrogate", "isNumber", "isPunctuation",
            "isSeparator", "isSurrogate", "isSurrogatePair", "isSymbol", "isUpper", "isWhiteSpace"),
        "Async" to listOf("start", "run", "runToCompletion"),
        "Task" to listOf("delay", "whenAll", "whenAny"),
        "TaskCompletionSource" to listOf("getTask", "setCanceled", "setException", "setResult"),
        "CancellationTokenSource" to listOf(
            "isCancellationRequested", "getToken", "cancel", "cancelAfter"),
        "CancellationToken" to listOf(
            "isCancellationRequested", "register", "throwIfCancellationRequested")
    )

    /** Namespaces that are also callable constructors, see `27_Random-Library.md` and `31_Async-Library.md`. */
    private val CALLABLE_NAMESPACES = setOf(
        "Random", "TaskCompletionSource", "CancellationTokenSource", "CancellationToken")

    /** `20_Metamethods.md`, in documentation order. */
    private val META_METHODS = listOf(
        "__call", "__eq", "__gt", "__gte", "__lt", "__lte", "__in",
        "__add", "__sub", "__mul", "__div", "__mod", "__pow", "__neg",
        "__and", "__or", "__xor", "__lshift", "__rshift", "__not", "__slice",
        "__number", "__bool", "__string", "__serialize", "__hash")

    /** `14_Value-Functions.md`: defined for every value. */
    private val ANY_MEMBERS = listOf("getType", "toString", "serialize", "getPrototype")

    private val VALUE_MEMBERS: Map<ValueKind, List<String>> = mapOf(
        ValueKind.NUMBER to listOf("isNaN"),
        ValueKind.BOOL to emptyList(),
        ValueKind.STRING to listOf(
            "charAt", "charCodeAt", "contains", "endsWith", "indexOf", "insert", "lastIndexOf",
            "normalize", "replace", "split", "startsWith", "substring", "toUpper", "toLower",
            "trim", "length", "format", "getEnumerator"),
        ValueKind.ARRAY to listOf(
            "add", "clear", "contains", "indexOf", "insert", "lastIndexOf", "remove", "removeAt",
            "sort", "sortDescending", "length", "getEnumerator"),
        ValueKind.OBJECT to listOf(
            "add", "clear", "containsKey", "containsValue", "get", "remove", "length",
            "getEnumerator", "setPrototype", "lock", "setPrototypeAndLock"),
        ValueKind.FUNCTION to listOf("getName")
    )

    @JvmStatic
    fun namespaceNames(): Set<String> = NAMESPACES.keys

    @JvmStatic
    fun isNamespace(name: String): Boolean = NAMESPACES.containsKey(name)

    @JvmStatic
    fun namespaceMembers(namespace: String): List<String> = NAMESPACES[namespace] ?: emptyList()

    /** Namespace names that can also be invoked as constructors, e.g. `Random(seed)`. */
    @JvmStatic
    fun isCallableNamespace(name: String): Boolean = CALLABLE_NAMESPACES.contains(name)

    @JvmStatic
    fun metaMethods(): List<String> = META_METHODS

    @JvmStatic
    fun isMetaMethod(name: String): Boolean = META_METHODS.contains(name)

    /** Members that every value exposes, regardless of its kind. */
    @JvmStatic
    fun anyMembers(): List<String> = ANY_MEMBERS

    /** Members documented for [kind] only. */
    @JvmStatic
    fun valueMembers(kind: ValueKind): List<String> = VALUE_MEMBERS[kind] ?: emptyList()

    /** Union of the universal members and the members of [kind], de-duplicated. */
    @JvmStatic
    fun allMembers(kind: ValueKind): List<String> {
        val result = LinkedHashSet<String>(ANY_MEMBERS)
        result.addAll(valueMembers(kind))
        return result.toList()
    }

    /**
     * Whether a name from the built-in list is a function rather than a constant, a namespace object or a
     * value-only member such as `PI`.
     */
    @JvmStatic
    fun isCallableBuiltin(name: String): Boolean {
        if (NAMESPACES.containsKey(name)) return CALLABLE_NAMESPACES.contains(name)
        if (name == "PI" || name == "E") return false
        return !NAME_CONSTANTS.contains(name)
    }

    private val NAME_CONSTANTS = setOf(
        "global", "undefined", "null", "true", "false", "NaN", "Infinity")
}
