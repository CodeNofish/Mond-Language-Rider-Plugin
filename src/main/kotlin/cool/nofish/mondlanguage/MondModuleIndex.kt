package cool.nofish.mondlanguage

import com.intellij.openapi.project.Project
import com.intellij.openapi.util.Key
import com.intellij.openapi.vfs.LocalFileSystem
import com.intellij.openapi.vfs.VfsUtilCore
import com.intellij.openapi.vfs.VirtualFile
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiManager
import com.intellij.psi.util.CachedValue
import com.intellij.psi.util.CachedValueProvider
import com.intellij.psi.util.CachedValuesManager
import com.intellij.psi.util.PsiModificationTracker
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.unity.MondUnitySupport
import cool.nofish.mondlanguage.psi.MondDestructField
import cool.nofish.mondlanguage.psi.MondExportStatement
import cool.nofish.mondlanguage.psi.MondFromImportStatement
import cool.nofish.mondlanguage.psi.MondImportBindings
import cool.nofish.mondlanguage.psi.MondImportStatement
import cool.nofish.mondlanguage.psi.MondModuleReference
import cool.nofish.mondlanguage.psi.MondNamedBinding
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull
import org.jetbrains.annotations.Nullable

object MondModuleIndex {
    private val EXPORTS_KEY = Key<CachedValue<List<MondSymbol>>>("mond.exports")
    private val IMPORTS_KEY = Key<CachedValue<List<MondSymbol>>>("mond.imports")
    private val IMPORTERS_KEY = Key<CachedValue<List<PsiFile>>>("mond.importers")
    private const val IMPORTERS_LIMIT = 50

    @JvmStatic
    @NotNull
    fun listModules(@NotNull context: PsiElement): List<PsiFile> {
        val project = context.project
        val settings = MondUtil.settings(project)
        val directories = mutableListOf<VirtualFile>()
        val containingFile = context.containingFile
        if (settings.isSearchBesideScript() && containingFile != null) {
            val source = containingFile.originalFile.virtualFile
            if (source != null && source.parent != null) directories.add(source.parent)
        }
        for (configured in settings.getSearchDirectories()) {
            val directory = resolveDirectory(project, configured)
            if (directory != null && !directories.contains(directory)) directories.add(directory)
        }
        val assets = MondUnitySupport.getAssetsDirectory(project)
        if (assets != null && !directories.contains(assets)) directories.add(assets)
        val result = mutableListOf<PsiFile>()
        val seen = HashSet<String>()
        for (directory in directories) {
            collectModules(directory, 0, project, seen, result)
        }
        return result.toList()
    }

    private fun collectModules(
        directory: VirtualFile,
        depth: Int,
        project: Project,
        seen: MutableSet<String>,
        result: MutableList<PsiFile>
    ) {
        if (depth > MondUtil.settings(project).getModuleSearchDepth()) return
        for (child in directory.children) {
            if (child.isDirectory) {
                collectModules(child, depth + 1, project, seen, result)
            } else if (MondUtil.hasModuleExtension(child.name) && seen.add(child.path)) {
                val file = PsiManager.getInstance(project).findFile(child)
                if (file != null) result.add(file)
            }
        }
    }

    @JvmStatic
    @NotNull
    fun moduleName(@NotNull element: PsiElement): String {
        val text = if (element.node?.elementType == MondTypes.MODULE_REFERENCE) referenceText(element) else element.text
        return normalizeModuleName(text)
    }

    /** File name without the module extension, matching what completion and module references show. */
    @JvmStatic
    @NotNull
    fun baseName(@NotNull file: PsiFile): String {
        val name = normalizeModuleName(file.name)
        val dot = name.lastIndexOf('.')
        return if (dot > 0) name.substring(0, dot) else name
    }

    /**
     * Import text for a module: the bare base name when the module sits next to the current file or directly
     * inside a configured search directory, otherwise a quoted path relative to the current file. Matches the
     * rules described in {@code MondLanguageDocs/11_Modules.md}.
     */
    @JvmStatic
    @NotNull
    fun moduleReferenceFor(@NotNull target: PsiFile, @Nullable context: PsiElement?): String {
        val base = baseName(target)
        val targetFile = target.virtualFile
        if (context == null || targetFile == null) return base
        val source = context.containingFile ?: return base
        val sourceFile = source.originalFile.virtualFile ?: return base
        val sourceDirectory = sourceFile.parent ?: return base
        val targetDirectory = targetFile.parent ?: return base
        if (sourceDirectory == targetDirectory) return base

        val project = context.project
        for (configured in MondUtil.settings(project).getSearchDirectories()) {
            val directory = resolveDirectory(project, configured)
            if (directory != null && directory == targetDirectory) return base
        }

        val relative = VfsUtilCore.getRelativePath(targetFile, sourceDirectory, '/')
        return if (relative == null) base else "\"$relative\""
    }

    @JvmStatic
    @NotNull
    fun resolveModule(@NotNull context: PsiElement, @NotNull rawName: String): List<PsiFile> =
        resolveModule(context, rawName, MondUtil.settings(context.project))

    @JvmStatic
    @NotNull
    fun resolveModule(
        @NotNull context: PsiElement,
        @NotNull rawName: String,
        @NotNull settings: MondProjectSettings
    ): List<PsiFile> {
        val name = normalizeModuleName(rawName).replace('\\', '/')
        if (name.isEmpty()) return emptyList()

        val project = context.project
        val directories = mutableListOf<VirtualFile>()
        val containingFile = context.containingFile
        if (settings.isSearchBesideScript() && containingFile != null) {
            val source = containingFile.originalFile.virtualFile
            if (source != null && source.parent != null) directories.add(source.parent)
        }
        for (configured in settings.getSearchDirectories()) {
            val directory = resolveDirectory(project, configured)
            if (directory != null && !directories.contains(directory)) directories.add(directory)
        }
        val assets = MondUnitySupport.getAssetsDirectory(project)
        if (assets != null && !directories.contains(assets)) directories.add(assets)

        val candidates = mutableListOf<String>()
        if (MondUtil.hasModuleExtension(name)) {
            candidates.add(name)
        } else {
            candidates.add(name)
            candidates.add("$name.mnd")
            candidates.add("$name.mond")
        }

        val result = mutableListOf<PsiFile>()
        val canonicalPaths = HashSet<String>()
        for (directory in directories) {
            for (candidate in candidates) {
                val found = directory.findFileByRelativePath(candidate)
                if (found == null || !found.isValid || found.isDirectory) continue
                if (!canonicalPaths.add(found.path)) continue
                val file = PsiManager.getInstance(project).findFile(found)
                if (file != null) result.add(file)
            }
        }
        return result.toList()
    }

    private fun resolveDirectory(project: Project, path: String): VirtualFile? {
        val normalized = path.trim().replace('\\', '/')
        if (normalized.isEmpty()) return null
        val fullPath = if (normalized.startsWith("/") || normalized.matches("^[A-Za-z]:/.*".toRegex())) {
            normalized
        } else {
            project.basePath?.let { "$it/$normalized" } ?: normalized
        }
        return LocalFileSystem.getInstance().findFileByPath(fullPath)
    }

    @JvmStatic
    @NotNull
    fun exportedSymbols(@NotNull file: PsiFile): List<MondSymbol> = exportedSymbols(file, HashSet())

    private fun exportedSymbols(file: PsiFile, visited: MutableSet<PsiFile>): List<MondSymbol> {
        if (!visited.add(file)) return emptyList()
        return CachedValuesManager.getManager(file.project).getCachedValue(
            file,
            EXPORTS_KEY,
            CachedValueProvider<List<MondSymbol>> {
                val symbols = LinkedHashMap<String, MondSymbol>()
                for (declaration in MondUtil.declarationsInFile(file)) {
                    val kind = declarationKind(declaration)
                    if (kind != MondSymbol.Kind.CONST && kind != MondSymbol.Kind.FUNCTION
                        && kind != MondSymbol.Kind.SEQ
                    ) continue
                    if (!MondUtil.isTopLevelDeclaration(declaration)) continue
                    if (isExportedDeclaration(declaration)) {
                        val symbol = MondSymbol.of(declaration, kind, true)
                        symbols.putIfAbsent(symbol.name(), symbol)
                    }
                }
                for (statement in PsiTreeUtil.findChildrenOfType(file, MondExportStatement::class.java)) {
                    val reference = statement.moduleReference
                    if (reference == null || declarationIn(statement) != null) continue
                    for (target in resolveModule(file, moduleName(reference))) {
                        for (symbol in exportedSymbols(target, visited)) {
                            symbols.putIfAbsent(symbol.name(), symbol)
                        }
                    }
                }
                CachedValueProvider.Result.create(
                    symbols.values.toList(),
                    PsiModificationTracker.getInstance(file.project),
                    MondUtil.settings(file.project)
                )
            },
            false
        )
    }

    @JvmStatic
    @NotNull
    fun importBindings(@NotNull file: PsiFile): List<MondSymbol> =
        CachedValuesManager.getManager(file.project).getCachedValue(
            file,
            IMPORTS_KEY,
            CachedValueProvider<List<MondSymbol>> {
                val result = mutableListOf<MondSymbol>()
                for (statement in PsiTreeUtil.findChildrenOfType(file, MondImportStatement::class.java)) {
                    val reference = PsiTreeUtil.findChildOfType(statement, MondModuleReference::class.java)
                        ?: continue
                    val name = moduleName(reference)
                    val alias = aliasFor(reference, name)
                    for (module in resolveModule(file, name)) {
                        result.add(MondSymbol(alias, MondSymbol.Kind.MODULE, reference, true, module))
                    }
                }
                for (statement in PsiTreeUtil.findChildrenOfType(file, MondFromImportStatement::class.java)) {
                    val reference = PsiTreeUtil.findChildOfType(statement, MondModuleReference::class.java)
                        ?: continue
                    val bindings = PsiTreeUtil.findChildOfType(statement, MondImportBindings::class.java)
                        ?: continue
                    val exported = LinkedHashMap<String, MondSymbol>()
                    for (module in resolveModule(file, moduleName(reference))) {
                        for (symbol in exportedSymbols(module)) exported.putIfAbsent(symbol.name(), symbol)
                    }
                    for (field in bindings.destructFieldList) {
                        val names = field.namedBindingList
                        if (names.isEmpty()) continue
                        val imported = names[0].name ?: continue
                        val local: MondNamedBinding = if (names.size > 1) names[1] else names[0]
                        val localName = local.name ?: continue
                        val target = exported[imported]
                        result.add(
                            MondSymbol(
                                localName, MondSymbol.Kind.IMPORT_BINDING, local, true,
                                target?.declaration()
                            )
                        )
                    }
                }
                CachedValueProvider.Result.create(
                    result.toList(),
                    PsiModificationTracker.getInstance(file.project),
                    MondUtil.settings(file.project)
                )
            },
            false
        )

    /**
     * Modules that import the given module file, limited to the configured module search scope.
     * Used by line markers so that an exported declaration can navigate to its importers.
     */
    @JvmStatic
    @NotNull
    fun importersOf(@NotNull file: PsiFile): List<PsiFile> {
        if (file.virtualFile == null) return emptyList()
        return CachedValuesManager.getManager(file.project).getCachedValue(
            file,
            IMPORTERS_KEY,
            CachedValueProvider<List<PsiFile>> {
                val result = mutableListOf<PsiFile>()
                for (candidate in listModules(file)) {
                    val candidateVirtualFile = candidate.virtualFile
                    if (candidateVirtualFile == null || candidateVirtualFile == file.virtualFile) continue
                    if (importsModule(candidate, file)) {
                        result.add(candidate)
                        if (result.size >= IMPORTERS_LIMIT) break
                    }
                }
                CachedValueProvider.Result.create(
                    result.toList(),
                    PsiModificationTracker.getInstance(file.project),
                    MondUtil.settings(file.project)
                )
            },
            false
        )
    }

    private fun importsModule(candidate: PsiFile, target: PsiFile): Boolean {
        val targetFile = target.virtualFile ?: return false
        for (statement in PsiTreeUtil.findChildrenOfType(candidate, MondImportStatement::class.java)) {
            val reference = statement.moduleReference
            if (reference != null && resolvesTo(candidate, reference, targetFile)) return true
        }
        for (statement in PsiTreeUtil.findChildrenOfType(candidate, MondFromImportStatement::class.java)) {
            val reference = PsiTreeUtil.findChildOfType(statement, MondModuleReference::class.java)
            if (reference != null && resolvesTo(candidate, reference, targetFile)) return true
        }
        for (statement in PsiTreeUtil.findChildrenOfType(candidate, MondExportStatement::class.java)) {
            val reference = statement.moduleReference
            if (reference == null || declarationIn(statement) != null) continue
            if (resolvesTo(candidate, reference, targetFile)) return true
        }
        return false
    }

    private fun resolvesTo(candidate: PsiFile, reference: MondModuleReference, targetFile: VirtualFile): Boolean {
        for (module in resolveModule(candidate, moduleName(reference))) {
            if (targetFile == module.virtualFile) return true
        }
        return false
    }

    @JvmStatic
    @NotNull
    fun declarationKind(@NotNull declaration: PsiElement): MondSymbol.Kind {
        val type = declaration.node?.elementType
        if (type == MondTypes.VAR_BINDING) return MondSymbol.Kind.VAR
        if (type == MondTypes.CONST_BINDING) return MondSymbol.Kind.CONST
        if (type == MondTypes.FUNCTION_DECLARATION) return MondSymbol.Kind.FUNCTION
        if (type == MondTypes.SEQ_DECLARATION) return MondSymbol.Kind.SEQ
        if (type == MondTypes.UDO_DECLARATION) return MondSymbol.Kind.UDO
        if (type == MondTypes.PARAMETER) return MondSymbol.Kind.PARAMETER
        if (type == MondTypes.NAMED_BINDING) {
            if (isGlobalBinding(declaration)) return MondSymbol.Kind.GLOBAL
            return if (isDestructuredBinding(declaration)) MondSymbol.Kind.DESTRUCTURED_BINDING else MondSymbol.Kind.VAR
        }
        return MondSymbol.Kind.VAR
    }

    private fun isGlobalBinding(binding: PsiElement): Boolean {
        val parent = binding.parent
        return parent != null && parent.node?.elementType == MondTypes.DECLARE_GLOBALS_STATEMENT
    }

    private fun isDestructuredBinding(binding: PsiElement): Boolean {
        val parent = binding.parent ?: return false
        val type = parent.node?.elementType
        return type == MondTypes.DESTRUCT_FIELD || type == MondTypes.OBJECT_DESTRUCTURING
            || type == MondTypes.ARRAY_DESTRUCTURING || type == MondTypes.SWITCH_BINDING
    }

    @JvmStatic
    fun isValidBoundName(@NotNull name: String): Boolean {
        if (name.isEmpty() || !Character.isUpperCase(name[0])) return false
        for (i in 1 until name.length) {
            val c = name[i]
            if (!Character.isLetterOrDigit(c) && c != '_') return false
        }
        return true
    }

    @JvmStatic
    fun isExportedDeclaration(@NotNull declaration: PsiElement): Boolean {
        var current: PsiElement? = declaration.parent
        while (current != null && current !is PsiFile) {
            if (current.node?.elementType == MondTypes.EXPORT_STATEMENT) return true
            if (current.node?.elementType == MondTypes.DECORATOR_STATEMENT) {
                for (child in current.children) {
                    if (child.node?.elementType == MondTypes.EXPORT) return true
                }
            }
            current = current.parent
        }
        return false
    }

    private fun declarationIn(statement: MondExportStatement): PsiElement? {
        statement.udoDeclaration?.let { return it }
        statement.functionDeclaration?.let { return it }
        statement.seqDeclaration?.let { return it }
        return statement.constDeclaration
    }

    private fun referenceText(reference: PsiElement): String {
        for (child in reference.children) {
            if (child.node?.elementType == MondTypes.IDENTIFIER || child.node?.elementType == MondTypes.STRING) {
                return child.text
            }
        }
        return reference.text
    }

    private fun aliasFor(reference: PsiElement, moduleName: String): String {
        for (child in reference.children) {
            if (child.node?.elementType == MondTypes.IDENTIFIER) return child.text
        }
        val base = moduleName.substring(moduleName.lastIndexOf('/') + 1)
        val dot = base.lastIndexOf('.')
        return if (dot > 0) base.substring(0, dot) else base
    }

    @JvmStatic
    @NotNull
    fun normalizeModuleName(@NotNull raw: String): String {
        var name = raw.trim().replace('\\', '/')
        if (name.length >= 2) {
            val first = name[0]
            val last = name[name.length - 1]
            if ((first == '"' && last == '"') || (first == '\'' && last == '\'')) {
                name = name.substring(1, name.length - 1)
            }
        }
        return name
    }
}
