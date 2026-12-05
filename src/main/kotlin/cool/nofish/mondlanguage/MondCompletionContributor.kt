package cool.nofish.mondlanguage

import com.intellij.codeInsight.completion.CompletionContributor
import com.intellij.codeInsight.completion.CompletionParameters
import com.intellij.codeInsight.completion.CompletionProvider
import com.intellij.codeInsight.completion.CompletionResultSet
import com.intellij.codeInsight.completion.CompletionType
import com.intellij.codeInsight.lookup.LookupElementBuilder
import com.intellij.patterns.PlatformPatterns
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.util.PsiTreeUtil
import com.intellij.util.ProcessingContext
import cool.nofish.mondlanguage.completion.MondCompletionContext
import cool.nofish.mondlanguage.completion.MondLibrarySymbols
import cool.nofish.mondlanguage.completion.MondMemberResolver
import cool.nofish.mondlanguage.psi.MondFromImportStatement
import cool.nofish.mondlanguage.psi.MondModuleReference
import java.util.LinkedHashSet
import javax.swing.Icon

/**
 * Context aware completion. Every caret position is classified once by [MondCompletionContext]
 * and only the candidates that belong there are produced, so keyword noise never leaks into member or
 * decorator positions.
 */
class MondCompletionContributor : CompletionContributor() {
    init {
        extend(
            CompletionType.BASIC,
            PlatformPatterns.psiElement().withLanguage(MondLanguage.INSTANCE),
            object : CompletionProvider<CompletionParameters>() {
                override fun addCompletions(
                    parameters: CompletionParameters,
                    context: ProcessingContext,
                    result: CompletionResultSet
                ) {
                    val position = parameters.position
                    when (MondCompletionContext.detect(position)) {
                        MondCompletionContext.Kind.NONE -> {
                        }
                        MondCompletionContext.Kind.MODULE_REFERENCE -> completeModules(position, result)
                        MondCompletionContext.Kind.IMPORT_BINDING -> completeImportBindings(position, result)
                        MondCompletionContext.Kind.MEMBER -> completeMembers(position, result)
                        MondCompletionContext.Kind.DECORATOR -> completeDecorators(position, result)
                        MondCompletionContext.Kind.OBJECT_KEY -> completeObjectKeys(position, result)
                        MondCompletionContext.Kind.CALL_ARGUMENT -> completeCallArguments(position, result)
                        MondCompletionContext.Kind.GENERAL -> completeGeneral(position, result)
                    }
                }
            }
        )
    }

    /** Statement and expression position: the full keyword, constant, built-in and symbol set. */
    private fun completeGeneral(position: PsiElement, result: CompletionResultSet) {
        val seen = LinkedHashSet<String>()
        for (keyword in MondUtil.keywords()) {
            add(result, seen, keyword, MondI18n.message("completion.keyword"), MondIcons.FILE)
        }
        for (constant in MondUtil.constants()) {
            add(result, seen, constant, MondI18n.message("completion.constant"), MondIcons.FILE)
        }
        for (builtin in MondUtil.builtins(position.project)) {
            add(result, seen, builtin, MondI18n.message("completion.builtin"), MondIcons.FUNCTION)
        }
        addSymbols(position, result, seen)
    }

    /**
     * Call argument position: callable symbols plus constants and scoped variables, because variables may
     * hold functions and literal arguments are common.
     */
    private fun completeCallArguments(position: PsiElement, result: CompletionResultSet) {
        val seen = LinkedHashSet<String>()
        for (symbol in MondScopeResolver.visibleSymbols(position)) {
            addSymbol(result, seen, symbol)
        }
        for (constant in MondUtil.constants()) {
            add(result, seen, constant, MondI18n.message("completion.constant"), MondIcons.FILE)
        }
        for (builtin in MondUtil.builtins(position.project)) {
            add(result, seen, builtin, MondI18n.message("completion.builtin"), MondIcons.FUNCTION)
        }
    }

    /** Decorator position: only resolvable functions and sequences. */
    private fun completeDecorators(position: PsiElement, result: CompletionResultSet) {
        val seen = LinkedHashSet<String>()
        for (symbol in MondScopeResolver.visibleSymbols(position)) {
            if (!MondUtil.isCallable(symbol)) continue
            addSymbol(result, seen, symbol)
        }
        for (builtin in MondUtil.builtins(position.project)) {
            if (!MondLibrarySymbols.isCallableBuiltin(builtin)) continue
            add(result, seen, builtin, MondI18n.message("completion.builtin"), MondIcons.FUNCTION)
        }
    }

    /** Object initializer key or string index: the documented meta methods. */
    private fun completeObjectKeys(position: PsiElement, result: CompletionResultSet) {
        val seen = LinkedHashSet<String>()
        for (metaMethod in MondLibrarySymbols.metaMethods()) {
            add(result, seen, metaMethod, MondI18n.message("completion.metamethod"), MondIcons.FUNCTION)
        }
    }

    /** Member position: module exports, library namespaces, object fields and value members only. */
    private fun completeMembers(position: PsiElement, result: CompletionResultSet) {
        val seen = LinkedHashSet<String>()
        for (member in MondMemberResolver.members(position)) {
            if (!seen.add(member.name())) continue
            result.addElement(
                LookupElementBuilder.create(member.name())
                    .withIcon(iconFor(member.kind()))
                    .withTypeText(member.typeText(), true)
            )
        }
    }

    private fun completeModules(position: PsiElement, result: CompletionResultSet) {
        val seen = LinkedHashSet<String>()
        for (file in MondModuleIndex.listModules(position)) {
            var name = MondModuleIndex.normalizeModuleName(file.name)
            val dot = name.lastIndexOf('.')
            if (dot > 0) name = name.substring(0, dot)
            add(result, seen, name, MondI18n.message("completion.module"), MondIcons.FILE)
        }
    }

    private fun completeImportBindings(position: PsiElement, result: CompletionResultSet) {
        val statement = PsiTreeUtil.getParentOfType(position, MondFromImportStatement::class.java)
        val reference: MondModuleReference? = if (statement == null) null
        else PsiTreeUtil.findChildOfType(statement, MondModuleReference::class.java)
        if (reference == null) return
        val seen = LinkedHashSet<String>()
        for (module in MondModuleIndex.resolveModule(position, MondModuleIndex.moduleName(reference))) {
            for (symbol in MondModuleIndex.exportedSymbols(module)) {
                add(result, seen, symbol.name(), MondI18n.message("completion.export"), iconFor(symbol.kind()))
            }
        }
    }

    private fun addSymbols(position: PsiElement, result: CompletionResultSet, seen: MutableSet<String>) {
        for (symbol in MondScopeResolver.visibleSymbols(position)) {
            addSymbol(result, seen, symbol)
        }
    }

    private fun addSymbol(result: CompletionResultSet, seen: MutableSet<String>, symbol: MondSymbol) {
        add(result, seen, symbol.name(), typeText(symbol), iconFor(symbol.kind()))
    }

    private fun add(result: CompletionResultSet, seen: MutableSet<String>, name: String, type: String, icon: Icon) {
        if (seen.add(name)) {
            result.addElement(LookupElementBuilder.create(name).withIcon(icon).withTypeText(type, true))
        }
    }

    private fun typeText(symbol: MondSymbol): String = when (symbol.kind()) {
        MondSymbol.Kind.FUNCTION -> MondI18n.message("completion.fun")
        MondSymbol.Kind.SEQ -> MondI18n.message("completion.seq")
        MondSymbol.Kind.UDO -> MondI18n.message("completion.udo")
        MondSymbol.Kind.CONST -> MondI18n.message("completion.const")
        MondSymbol.Kind.PARAMETER -> MondI18n.message("completion.parameter")
        MondSymbol.Kind.IMPORT_BINDING -> MondI18n.message("completion.import")
        MondSymbol.Kind.MODULE -> MondI18n.message("completion.module")
        MondSymbol.Kind.BUILTIN -> MondI18n.message("completion.builtin")
        MondSymbol.Kind.DESTRUCTURED_BINDING -> MondI18n.message("completion.binding")
        else -> MondI18n.message("completion.var")
    }

    private fun iconFor(kind: MondSymbol.Kind): Icon = when (kind) {
        MondSymbol.Kind.FUNCTION, MondSymbol.Kind.SEQ, MondSymbol.Kind.UDO -> MondIcons.FUNCTION
        MondSymbol.Kind.CONST -> MondIcons.CONSTANT
        MondSymbol.Kind.MODULE -> MondIcons.FILE
        else -> MondIcons.VARIABLE
    }
}
