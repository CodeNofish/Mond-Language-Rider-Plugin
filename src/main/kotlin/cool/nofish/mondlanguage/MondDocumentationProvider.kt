package cool.nofish.mondlanguage

import com.intellij.lang.documentation.AbstractDocumentationProvider
import com.intellij.openapi.util.text.StringUtil
import com.intellij.psi.PsiComment
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiReference
import cool.nofish.mondlanguage.psi.MondFunctionDeclaration
import cool.nofish.mondlanguage.psi.MondParameterList
import cool.nofish.mondlanguage.psi.MondSeqDeclaration
import cool.nofish.mondlanguage.psi.MondTypes
import cool.nofish.mondlanguage.psi.MondUdoDeclaration

/**
 * Quick documentation (Ctrl+Q / hover) for declarations, parameters and imported modules.
 */
class MondDocumentationProvider : AbstractDocumentationProvider() {

    override fun generateDoc(element: PsiElement, originalElement: PsiElement?): String? {
        val reference = findModuleReference(element)
        if (reference != null) {
            return moduleDoc(reference)
        }
        val declaration = findDeclaration(element)
        if (declaration != null) {
            return declarationDoc(declaration)
        }
        return null
    }

    override fun getQuickNavigateInfo(element: PsiElement, originalElement: PsiElement?): String? {
        val moduleReference = findModuleReference(element)
        if (moduleReference != null) {
            val name = MondModuleIndex.moduleName(moduleReference)
            return MondI18n.message("doc.module") + " <b>" + escape(name) + "</b>"
        }
        val declaration = findDeclaration(element)
        if (declaration != null) {
            val signature = signature(declaration) ?: return null
            val file = declaration.containingFile
            val fileName = file?.name ?: ""
            return "<b>" + escape(signature) + "</b>" +
                (if (isExported(declaration)) " <i>" + escape(MondI18n.message("doc.exported")) + "</i>" else "") +
                " <font color=gray>" + escape(fileName) + "</font>"
        }
        return null
    }

    private fun findDeclaration(element: PsiElement): PsiElement? {
        val declaration = declarationAt(element)
        if (declaration != null) {
            return declaration
        }
        val reference: PsiReference? = element.reference
        if (reference != null) {
            val resolved = reference.resolve()
            val found = declarationAt(resolved)
            if (found != null) {
                return found
            }
        }
        // Leaf elements do not expose references directly in this plugin, resolve through language scope.
        if (element.node != null && element.node.elementType == MondTypes.IDENTIFIER
            && !MondUtil.isModuleName(element)
        ) {
            for (symbol in MondScopeResolver.resolve(element, element.text)) {
                val target = symbol.declaration()
                if (target != null) {
                    return target
                }
            }
        }
        return null
    }

    private fun declarationAt(element: PsiElement?): PsiElement? {
        var current = element
        var depth = 0
        while (current != null && depth++ < 4) {
            val type = if (current.node == null) null else current.node.elementType
            if (type == MondTypes.FUNCTION_DECLARATION
                || type == MondTypes.SEQ_DECLARATION
                || type == MondTypes.UDO_DECLARATION
                || type == MondTypes.CONST_DECLARATION
                || type == MondTypes.VAR_DECLARATION
                || type == MondTypes.PARAMETER
            ) {
                return current
            }
            if (current is PsiFile) {
                return null
            }
            current = current.parent
        }
        return null
    }

    private fun findModuleReference(element: PsiElement?): PsiElement? {
        var current = element
        var depth = 0
        while (current != null && depth++ < 3) {
            if (current.node != null && current.node.elementType == MondTypes.MODULE_REFERENCE) {
                return current
            }
            if (current is PsiFile) {
                return null
            }
            current = current.parent
        }
        return null
    }

    private fun declarationDoc(declaration: PsiElement): String? {
        val signature = signature(declaration) ?: return null
        val html = StringBuilder()
        html.append("<b>").append(escape(signature)).append("</b>")
        if (isExported(declaration)) {
            html.append(" <i>").append(escape(MondI18n.message("doc.exported"))).append("</i>")
        }
        val file = declaration.containingFile
        if (file != null) {
            html.append("<br><font color=gray>").append(escape(file.name)).append("</font>")
        }

        val parameterDoc = parameterDescriptions(declaration)
        if (parameterDoc.isNotEmpty()) {
            html.append("<hr><b>").append(escape(MondI18n.message("doc.parameters"))).append("</b><ul>")
            for (parameter in parameterDoc) {
                html.append("<li>").append(escape(parameter)).append("</li>")
            }
            html.append("</ul>")
        }

        val comment = leadingComment(declaration)
        if (comment != null && comment.isNotBlank()) {
            html.append("<hr>").append(escape(comment).replace("\n", "<br>"))
        }
        return html.toString()
    }

    private fun moduleDoc(reference: PsiElement): String {
        val name = MondModuleIndex.moduleName(reference)
        val modules = MondModuleIndex.resolveModule(reference, name)
        if (modules.isEmpty()) {
            return "<b>" + escape(MondI18n.message("doc.module")) + " " + escape(name) +
                "</b><br><font color=red>" + escape(MondI18n.message("doc.module.not.found")) + "</font>"
        }
        val html = StringBuilder("<b>").append(escape(MondI18n.message("doc.module")))
            .append(" ").append(escape(name)).append("</b>")
        for (module in modules) {
            val virtualFile = module.virtualFile
            if (virtualFile != null) {
                html.append("<br><font color=gray>").append(escape(virtualFile.path)).append("</font>")
            }
            val symbols = MondModuleIndex.exportedSymbols(module)
            html.append("<hr><b>").append(escape(MondI18n.message("doc.exports"))).append("</b>")
            if (symbols.isEmpty()) {
                html.append("<br><i>").append(escape(MondI18n.message("doc.none"))).append("</i>")
                continue
            }
            html.append("<ul>")
            val limit = minOf(symbols.size, 50)
            for (i in 0 until limit) {
                val symbol = symbols[i]
                html.append("<li>").append(escape(describe(symbol))).append("</li>")
            }
            html.append("</ul>")
            if (symbols.size > limit) {
                html.append("<i>").append(escape(MondI18n.message("doc.more", symbols.size - limit))).append("</i>")
            }
        }
        return html.toString()
    }

    private fun describe(symbol: MondSymbol): String = when (symbol.kind()) {
        MondSymbol.Kind.FUNCTION, MondSymbol.Kind.SEQ, MondSymbol.Kind.UDO -> "fun " + symbol.name()
        MondSymbol.Kind.CONST -> "const " + symbol.name()
        else -> symbol.name()
    }

    private fun signature(declaration: PsiElement): String? {
        val type = declaration.node.elementType
        val name = MondUtil.nameOf(declaration)
        if (name == null || name.isBlank()) {
            return null
        }
        if (type == MondTypes.FUNCTION_DECLARATION) {
            return "fun " + name + parametersOf((declaration as MondFunctionDeclaration).parameterList)
        }
        if (type == MondTypes.SEQ_DECLARATION) {
            return "seq " + name + parametersOf((declaration as MondSeqDeclaration).parameterList)
        }
        if (type == MondTypes.UDO_DECLARATION) {
            return "udo " + name + parametersOf((declaration as MondUdoDeclaration).parameterList)
        }
        if (type == MondTypes.CONST_DECLARATION) {
            val text = declaration.text
            val cut = indexOfAny(text, "=", ";")
            return if (cut > 0) text.substring(0, cut).trim() else text.trim()
        }
        if (type == MondTypes.VAR_DECLARATION) {
            val text = declaration.text
            val cut = indexOfAny(text, "=", ";")
            return if (cut > 0) text.substring(0, cut).trim() else text.trim()
        }
        if (type == MondTypes.PARAMETER) {
            return "parameter " + name
        }
        return name
    }

    private fun parametersOf(parameters: MondParameterList?): String {
        if (parameters == null) {
            return "()"
        }
        val text = parameters.text
        return if (text.isBlank()) "()" else text
    }

    private fun parameterDescriptions(declaration: PsiElement): List<String> {
        val result = ArrayList<String>()
        val parameters: MondParameterList? = when (declaration) {
            is MondFunctionDeclaration -> declaration.parameterList
            is MondSeqDeclaration -> declaration.parameterList
            is MondUdoDeclaration -> declaration.parameterList
            else -> null
        }
        if (parameters == null) {
            return result
        }
        for (parameter in parameters.parameterList) {
            val name = MondUtil.nameOf(parameter)
            if (name != null) {
                result.add(name)
            }
        }
        return result
    }

    private fun leadingComment(declaration: PsiElement): String? {
        val comments = ArrayList<String>()
        var sibling = statementAnchor(declaration).prevSibling
        while (sibling != null) {
            if (sibling is PsiComment) {
                comments.add(0, commentText(sibling))
                sibling = sibling.prevSibling
                continue
            }
            if (sibling.text.isBlank()) {
                sibling = sibling.prevSibling
                continue
            }
            break
        }
        if (comments.isEmpty()) {
            return null
        }
        return comments.joinToString("\n")
    }

    /**
     * Climbs through statement wrappers so that comments written above `export`/`@decorator`
     * are still attributed to the declaration below them.
     */
    private fun statementAnchor(declaration: PsiElement): PsiElement {
        var anchor = declaration
        var parent = anchor.parent
        while (parent != null && parent.node != null) {
            val type = parent.node.elementType
            if (type != MondTypes.STATEMENT && type != MondTypes.EXPORT_STATEMENT
                && type != MondTypes.DECORATOR_STATEMENT
            ) {
                break
            }
            anchor = parent
            parent = anchor.parent
        }
        return anchor
    }

    private fun commentText(comment: PsiComment): String {
        val text = comment.text
        if (text.startsWith("//")) {
            return text.substring(2).trim()
        }
        if (text.startsWith("/*")) {
            val body = text.substring(2, maxOf(2, text.length - 2))
            val result = StringBuilder()
            for (line in body.split(Regex("\\R"))) {
                var trimmed = line.trim()
                if (trimmed.startsWith("*")) {
                    trimmed = trimmed.substring(1).trim()
                }
                if (trimmed.isNotEmpty()) {
                    if (result.isNotEmpty()) {
                        result.append('\n')
                    }
                    result.append(trimmed)
                }
            }
            return result.toString()
        }
        return text
    }

    private fun isExported(declaration: PsiElement): Boolean {
        var current = declaration.parent
        var depth = 0
        while (current != null && current !is PsiFile && depth++ < 5) {
            val type = if (current.node == null) null else current.node.elementType
            if (type == MondTypes.EXPORT_STATEMENT) {
                return true
            }
            if (type == MondTypes.DECORATOR_STATEMENT) {
                for (child in current.children) {
                    if (child.node != null && child.node.elementType == MondTypes.EXPORT) {
                        return true
                    }
                }
            }
            current = current.parent
        }
        return false
    }

    private fun indexOfAny(text: String, vararg needles: String): Int {
        var result = -1
        for (needle in needles) {
            val index = text.indexOf(needle)
            if (index >= 0 && (result < 0 || index < result)) {
                result = index
            }
        }
        return result
    }

    private fun escape(text: String): String = StringUtil.escapeXmlEntities(text)
}
