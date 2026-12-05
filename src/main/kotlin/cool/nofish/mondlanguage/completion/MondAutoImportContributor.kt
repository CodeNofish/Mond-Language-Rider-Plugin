package cool.nofish.mondlanguage.completion

import com.intellij.codeInsight.completion.CompletionContributor
import com.intellij.codeInsight.completion.CompletionParameters
import com.intellij.codeInsight.completion.CompletionProvider
import com.intellij.codeInsight.completion.CompletionResultSet
import com.intellij.codeInsight.completion.CompletionType
import com.intellij.codeInsight.lookup.LookupElementBuilder
import com.intellij.patterns.PlatformPatterns
import com.intellij.psi.PsiElement
import com.intellij.util.ProcessingContext
import cool.nofish.mondlanguage.MondIcons
import cool.nofish.mondlanguage.MondLanguage
import cool.nofish.mondlanguage.MondModuleIndex
import cool.nofish.mondlanguage.MondScopeResolver
import cool.nofish.mondlanguage.MondSymbol
import cool.nofish.mondlanguage.MondUtil
import javax.swing.Icon

/**
 * Offers symbols that are exported by other modules and writes the matching `from ... import ...`
 * statement when the user accepts a candidate.
 *
 * <p>Only statement / expression and decorator positions are handled; member, import and object key
 * positions are owned by `MondCompletionContributor` and must not gain cross-module names.
 */
class MondAutoImportContributor : CompletionContributor() {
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
                    val kind = MondCompletionContext.detect(position)
                    if (kind != MondCompletionContext.Kind.GENERAL
                            && kind != MondCompletionContext.Kind.DECORATOR) {
                        return
                    }
                    if (result.prefixMatcher.prefix.isEmpty()) return
                    addCandidates(position, kind, result)
                }
            }
        )
    }

    companion object {
        private fun addCandidates(
            position: PsiElement,
            kind: MondCompletionContext.Kind,
            result: CompletionResultSet
        ) {
            val existing = visibleNames(position)
            val seen = LinkedHashSet<String>()
            for (candidate in MondAutoImportCandidates.candidates(position)) {
                if (existing.contains(candidate.name()) || !seen.add(candidate.name())) continue
                if (kind == MondCompletionContext.Kind.DECORATOR && !isDecoratorKind(candidate.kind())) continue
                val moduleReference = MondModuleIndex.moduleReferenceFor(candidate.module(), position)
                if (moduleReference.isBlank()) continue
                val symbol = candidate.name()
                val module = candidate.module()
                result.addElement(
                    LookupElementBuilder.create(symbol)
                        .withIcon(iconFor(candidate.kind()))
                        .withTypeText("from $moduleReference", true)
                        .withInsertHandler { insertionContext, _ ->
                            MondImportInsertion.insert(
                                insertionContext.file,
                                symbol,
                                moduleReference,
                                insertionContext.editor
                            )
                        }
                )
                if (seen.size >= 200) return
            }
        }

        /** Names that already resolve, are built in, or are keywords: no import needed for those. */
        private fun visibleNames(position: PsiElement): Set<String> {
            val names = HashSet<String>()
            for (symbol in MondScopeResolver.visibleSymbols(position)) {
                names.add(symbol.name())
            }
            names.addAll(MondUtil.keywords())
            names.addAll(MondUtil.constants())
            names.addAll(MondUtil.builtins(position.project))
            names.addAll(MondLibrarySymbols.namespaceNames())
            return names
        }

        private fun isDecoratorKind(kind: MondSymbol.Kind): Boolean {
            return kind == MondSymbol.Kind.FUNCTION || kind == MondSymbol.Kind.SEQ || kind == MondSymbol.Kind.UDO
        }

        private fun iconFor(kind: MondSymbol.Kind): Icon = when (kind) {
            MondSymbol.Kind.FUNCTION, MondSymbol.Kind.SEQ, MondSymbol.Kind.UDO -> MondIcons.FUNCTION
            MondSymbol.Kind.CONST -> MondIcons.CONSTANT
            MondSymbol.Kind.MODULE -> MondIcons.FILE
            else -> MondIcons.VARIABLE
        }
    }
}
