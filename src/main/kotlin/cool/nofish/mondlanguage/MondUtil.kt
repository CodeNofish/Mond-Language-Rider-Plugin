package cool.nofish.mondlanguage

import com.intellij.openapi.project.Project
import com.intellij.openapi.util.Key
import com.intellij.openapi.vfs.VirtualFile
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiManager
import com.intellij.psi.PsiNameIdentifierOwner
import com.intellij.psi.search.FileTypeIndex
import com.intellij.psi.search.GlobalSearchScope
import com.intellij.psi.tree.IElementType
import com.intellij.psi.util.CachedValue
import com.intellij.psi.util.CachedValueProvider
import com.intellij.psi.util.CachedValuesManager
import com.intellij.psi.util.PsiModificationTracker
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.completion.MondLibrarySymbols
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull
import org.jetbrains.annotations.Nullable
import java.util.Locale

object MondUtil {
    private val DECLARATIONS_KEY = Key<CachedValue<List<PsiElement>>>("mond.declarations")
    private val MODULE_EXTENSIONS: List<String> = MondFileType.EXTENSIONS.map { ".$it" }

    private val DECLARATION_TYPES = setOf(
        MondTypes.VAR_BINDING,
        MondTypes.CONST_BINDING,
        MondTypes.FUNCTION_DECLARATION,
        MondTypes.SEQ_DECLARATION,
        MondTypes.UDO_DECLARATION,
        MondTypes.SWITCH_BINDING,
        MondTypes.PARAMETER,
        MondTypes.NAMED_BINDING
    )

    private val KEYWORDS = setOf(
        "var", "const", "fun", "return", "seq", "yield", "if", "else", "for", "foreach", "in",
        "while", "do", "break", "continue", "switch", "case", "default", "debugger", "global",
        "undefined", "null", "true", "false", "NaN", "Infinity", "import", "from", "export",
        "__declare_globals"
    )

    private val CONSTANTS = setOf(
        "global", "undefined", "null", "true", "false", "NaN", "Infinity"
    )

    private val BUILTINS = listOf(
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
    )

    @JvmStatic
    fun isDeclaration(@NotNull element: PsiElement): Boolean =
        DECLARATION_TYPES.contains(element.node.elementType)
                && !isImportSourceName(element)
                && !isImportBindingName(element)

    @JvmStatic
    fun isImportBindingName(@NotNull element: PsiElement): Boolean {
        val parent = element.parent
        if (parent == null || parent.node.elementType != MondTypes.DESTRUCT_FIELD) return false
        val grandParent = parent.parent
        return grandParent != null && grandParent.node.elementType == MondTypes.IMPORT_BINDINGS
    }

    @JvmStatic
    fun isDeclarationName(@NotNull identifier: PsiElement): Boolean {
        val parent = identifier.parent
        return parent != null && isDeclaration(parent)
    }

    @JvmStatic
    fun isMemberAccess(@NotNull element: PsiElement): Boolean {
        val previous = PsiTreeUtil.prevVisibleLeaf(element)
        return previous != null && previous.node.elementType == MondTypes.DOT
    }

    @JvmStatic
    fun isModuleName(@NotNull element: PsiElement): Boolean {
        val parent = element.parent
        return parent != null && parent.node.elementType == MondTypes.MODULE_REFERENCE
    }

    @JvmStatic
    fun isObjectKey(@NotNull identifier: PsiElement): Boolean {
        val parent = identifier.parent
        val next = PsiTreeUtil.nextVisibleLeaf(identifier)
        if (parent == null) return false
        val type = parent.node.elementType
        if (type == MondTypes.OBJECT_ENTRY) return true
        return type == MondTypes.OBJECT_INITIALIZER
                && next != null && next.node.elementType == MondTypes.COLON
    }

    @JvmStatic
    fun isImportSourceName(@NotNull element: PsiElement): Boolean {
        val parent = element.parent
        if (parent == null || parent.node.elementType != MondTypes.DESTRUCT_FIELD) return false
        var first: PsiElement? = null
        var colonSeen = false
        for (child in parent.children) {
            val type = child.node.elementType
            if (type == MondTypes.NAMED_BINDING && first == null && !colonSeen) first = child
            if (type == MondTypes.COLON) colonSeen = true
        }
        return colonSeen && element === first
    }

    @JvmStatic
    fun isRequireArgument(@NotNull element: PsiElement): Boolean {
        val previous = PsiTreeUtil.prevVisibleLeaf(element) ?: return false
        if (previous.node.elementType != MondTypes.LPAREN) return false
        val callee = PsiTreeUtil.prevVisibleLeaf(previous) ?: return false
        return callee.node.elementType == MondTypes.IDENTIFIER && callee.text == "require"
    }

    @JvmStatic
    fun isTopLevelDeclaration(@NotNull element: PsiElement): Boolean {
        var current = element
        while (current !is PsiFile) {
            val parent = current.parent
            if (parent is PsiFile) return true
            if (parent == null) return false
            current = parent
        }
        return false
    }

    @JvmStatic
    @Nullable
    fun nameOf(@Nullable element: PsiElement?): String? {
        if (element is PsiNameIdentifierOwner) {
            return element.name
        }
        return null
    }

    @JvmStatic
    @NotNull
    fun declarationsInFile(@NotNull file: PsiFile): List<PsiElement> {
        val manager = CachedValuesManager.getManager(file.project)
        return manager.getCachedValue<List<PsiElement>>(file, DECLARATIONS_KEY, {
            val result = ArrayList<PsiElement>()
            for (element in PsiTreeUtil.findChildrenOfType(file, PsiElement::class.java)) {
                if (isDeclaration(element) && nameOf(element) != null) {
                    result.add(element)
                }
            }
            CachedValueProvider.Result.create(
                result,
                PsiModificationTracker.getInstance(file.project)
            )
        }, false)
    }

    @JvmStatic
    @NotNull
    fun findDeclarations(@NotNull context: PsiElement, @NotNull name: String): List<PsiElement> =
        MondScopeResolver.resolve(context, name).mapNotNull { it.declaration() }

    @JvmStatic
    @NotNull
    fun findDeclarations(@NotNull project: Project, @NotNull name: String): List<PsiElement> {
        val result = ArrayList<PsiElement>()
        for (virtualFile in FileTypeIndex.getFiles(MondFileType.INSTANCE, GlobalSearchScope.allScope(project))) {
            val file = PsiManager.getInstance(project).findFile(virtualFile) ?: continue
            for (declaration in declarationsInFile(file)) {
                if (name == nameOf(declaration)) result.add(declaration)
            }
        }
        return result
    }

    @JvmStatic
    @Nullable
    fun resolveModule(@NotNull project: Project, @NotNull moduleName: String): PsiFile? {
        val files = findModuleFiles(project, moduleName)
        return if (files.isEmpty()) null else files[0]
    }

    @JvmStatic
    @Nullable
    fun resolveModule(@NotNull context: PsiElement, @NotNull moduleName: String): PsiFile? {
        val files = MondModuleIndex.resolveModule(context, moduleName)
        return if (files.isEmpty()) null else files[0]
    }

    @JvmStatic
    @NotNull
    fun findModuleFiles(@NotNull project: Project, @NotNull moduleName: String): List<PsiFile> {
        var name = moduleName.trim().replace('\\', '/')
        if (name.length >= 2) {
            val first = name[0]
            val last = name[name.length - 1]
            if ((first == '"' && last == '"') || (first == '\'' && last == '\'')) {
                name = name.substring(1, name.length - 1)
            }
        }
        if (name.isEmpty()) return emptyList()

        val candidates = if (hasModuleExtension(name)) {
            listOf(name)
        } else {
            listOf(name, "$name.mnd", "$name.mond")
        }

        val result = ArrayList<PsiFile>()
        val seen = LinkedHashSet<String>()
        for (configured in settings(project).getSearchDirectories()) {
            val normalized = configured.trim().replace('\\', '/')
            if (normalized.isEmpty()) continue
            val fullPath = if (normalized.startsWith("/") || Regex("^[A-Za-z]:/.*").matches(normalized)) {
                normalized
            } else {
                val basePath = project.basePath
                if (basePath == null) normalized else "$basePath/$normalized"
            }
            val directory = com.intellij.openapi.vfs.LocalFileSystem.getInstance().findFileByPath(fullPath)
                ?: continue
            for (candidate in candidates) {
                val found = directory.findFileByRelativePath(candidate) ?: continue
                if (!found.isValid || found.isDirectory) continue
                if (!seen.add(found.path)) continue
                val file = PsiManager.getInstance(project).findFile(found)
                if (file != null) result.add(file)
            }
        }
        return result.toList()
    }

    @JvmStatic
    fun hasModuleExtension(@NotNull fileName: String): Boolean {
        val lowerCase = fileName.lowercase(Locale.ROOT)
        for (extension in MODULE_EXTENSIONS) {
            if (lowerCase.endsWith(extension)) return true
        }
        return false
    }

    @JvmStatic
    @NotNull
    fun moduleFileName(@NotNull moduleName: String): String {
        val name = moduleName.trim()
        return if (hasModuleExtension(name)) name else "$name.${MondFileType.DEFAULT_EXTENSION}"
    }

    @JvmStatic
    @NotNull
    fun keywords(): Set<String> = KEYWORDS

    @JvmStatic
    @NotNull
    fun constants(): Set<String> = CONSTANTS

    @JvmStatic
    @NotNull
    fun builtins(): List<String> = BUILTINS

    @JvmStatic
    @NotNull
    fun builtins(@NotNull project: Project): List<String> {
        val result = LinkedHashSet<String>(BUILTINS)
        result.addAll(settings(project).getProvidedGlobals())
        return result.toList()
    }

    /**
     * Whether a symbol can be invoked. Used to keep keyword noise out of decorator positions and to order
     * call-argument candidates.
     */
    @JvmStatic
    fun isCallable(@NotNull symbol: MondSymbol): Boolean = when (symbol.kind()) {
        MondSymbol.Kind.FUNCTION, MondSymbol.Kind.SEQ, MondSymbol.Kind.UDO -> true
        MondSymbol.Kind.BUILTIN -> MondLibrarySymbols.isCallableBuiltin(symbol.name())
        MondSymbol.Kind.IMPORT_BINDING -> isFunctionDeclaration(symbol.target())
        else -> false
    }

    private fun isFunctionDeclaration(@Nullable element: PsiElement?): Boolean {
        if (element == null || element.node == null) return false
        val type = element.node.elementType
        return type == MondTypes.FUNCTION_DECLARATION
                || type == MondTypes.SEQ_DECLARATION
                || type == MondTypes.UDO_DECLARATION
    }

    @JvmStatic
    @NotNull
    fun settings(@NotNull project: Project): MondProjectSettings = MondProjectSettings.getInstance(project)

    /**
     * Names offered by the general completion context. Built from the same tables the contributor uses so a
     * new source never has to be registered twice.
     */
    @JvmStatic
    @NotNull
    fun allCompletionNames(@NotNull file: PsiFile): Set<String> {
        val result = LinkedHashSet<String>()
        result.addAll(KEYWORDS)
        result.addAll(CONSTANTS)
        result.addAll(builtins(file.project))
        result.addAll(MondLibrarySymbols.namespaceNames())
        for (declaration in declarationsInFile(file)) {
            val name = nameOf(declaration)
            if (name != null) result.add(name)
        }
        return result
    }
}
