package cool.nofish.mondlanguage;

import com.intellij.lang.documentation.AbstractDocumentationProvider;
import com.intellij.openapi.util.text.StringUtil;
import com.intellij.psi.PsiComment;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiReference;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.psi.MondConstDeclaration;
import cool.nofish.mondlanguage.psi.MondFunctionDeclaration;
import cool.nofish.mondlanguage.psi.MondModuleReference;
import cool.nofish.mondlanguage.psi.MondParameter;
import cool.nofish.mondlanguage.psi.MondParameterList;
import cool.nofish.mondlanguage.psi.MondSeqDeclaration;
import cool.nofish.mondlanguage.psi.MondTypes;
import cool.nofish.mondlanguage.psi.MondUdoDeclaration;
import cool.nofish.mondlanguage.psi.MondVarDeclaration;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.List;

/**
 * Quick documentation (Ctrl+Q / hover) for declarations, parameters and imported modules.
 */
public final class MondDocumentationProvider extends AbstractDocumentationProvider {

    @Override
    public @Nullable String generateDoc(PsiElement element, @Nullable PsiElement originalElement) {
        PsiElement reference = findModuleReference(element);
        if (reference != null) {
            return moduleDoc(reference);
        }
        PsiElement declaration = findDeclaration(element);
        if (declaration != null) {
            return declarationDoc(declaration);
        }
        return null;
    }

    @Override
    public @Nullable String getQuickNavigateInfo(PsiElement element, PsiElement originalElement) {
        PsiElement moduleReference = findModuleReference(element);
        if (moduleReference != null) {
            String name = MondModuleIndex.moduleName(moduleReference);
            return "module <b>" + escape(name) + "</b>";
        }
        PsiElement declaration = findDeclaration(element);
        if (declaration != null) {
            String signature = signature(declaration);
            if (signature == null) {
                return null;
            }
            PsiFile file = declaration.getContainingFile();
            String fileName = file == null ? "" : file.getName();
            return "<b>" + escape(signature) + "</b>"
                    + (isExported(declaration) ? " <i>(exported)</i>" : "")
                    + " <font color=gray>" + escape(fileName) + "</font>";
        }
        return null;
    }

    private @Nullable PsiElement findDeclaration(@NotNull PsiElement element) {
        PsiElement declaration = declarationAt(element);
        if (declaration != null) {
            return declaration;
        }
        PsiReference reference = element.getReference();
        if (reference != null) {
            PsiElement resolved = reference.resolve();
            PsiElement found = declarationAt(resolved);
            if (found != null) {
                return found;
            }
        }
        // Leaf elements do not expose references directly in this plugin, resolve through language scope.
        if (element.getNode() != null && element.getNode().getElementType() == MondTypes.IDENTIFIER
                && !MondUtil.isModuleName(element)) {
            for (MondSymbol symbol : MondScopeResolver.resolve(element, element.getText())) {
                PsiElement target = symbol.declaration();
                if (target != null) {
                    return target;
                }
            }
        }
        return null;
    }

    private static @Nullable PsiElement declarationAt(@Nullable PsiElement element) {
        PsiElement current = element;
        int depth = 0;
        while (current != null && depth++ < 4) {
            var type = current.getNode() == null ? null : current.getNode().getElementType();
            if (type == MondTypes.FUNCTION_DECLARATION
                    || type == MondTypes.SEQ_DECLARATION
                    || type == MondTypes.UDO_DECLARATION
                    || type == MondTypes.CONST_DECLARATION
                    || type == MondTypes.VAR_DECLARATION
                    || type == MondTypes.PARAMETER) {
                return current;
            }
            if (current instanceof PsiFile) {
                return null;
            }
            current = current.getParent();
        }
        return null;
    }

    private static @Nullable PsiElement findModuleReference(@Nullable PsiElement element) {
        PsiElement current = element;
        int depth = 0;
        while (current != null && depth++ < 3) {
            if (current.getNode() != null && current.getNode().getElementType() == MondTypes.MODULE_REFERENCE) {
                return current;
            }
            if (current instanceof PsiFile) {
                return null;
            }
            current = current.getParent();
        }
        return null;
    }

    private @Nullable String declarationDoc(@NotNull PsiElement declaration) {
        String signature = signature(declaration);
        if (signature == null) {
            return null;
        }
        StringBuilder html = new StringBuilder();
        html.append("<b>").append(escape(signature)).append("</b>");
        if (isExported(declaration)) {
            html.append(" <i>(exported)</i>");
        }
        PsiFile file = declaration.getContainingFile();
        if (file != null) {
            html.append("<br><font color=gray>").append(escape(file.getName())).append("</font>");
        }

        List<String> parameterDoc = parameterDescriptions(declaration);
        if (!parameterDoc.isEmpty()) {
            html.append("<hr><b>Parameters</b><ul>");
            for (String parameter : parameterDoc) {
                html.append("<li>").append(escape(parameter)).append("</li>");
            }
            html.append("</ul>");
        }

        String comment = leadingComment(declaration);
        if (comment != null && !comment.isBlank()) {
            html.append("<hr>").append(escape(comment).replace("\n", "<br>"));
        }
        return html.toString();
    }

    private @Nullable String moduleDoc(@NotNull PsiElement reference) {
        String name = MondModuleIndex.moduleName(reference);
        List<PsiFile> modules = MondModuleIndex.resolveModule(reference, name);
        if (modules.isEmpty()) {
            return "<b>module " + escape(name) + "</b><br><font color=red>Module not found</font>";
        }
        StringBuilder html = new StringBuilder("<b>module ").append(escape(name)).append("</b>");
        for (PsiFile module : modules) {
            var virtualFile = module.getVirtualFile();
            if (virtualFile != null) {
                html.append("<br><font color=gray>").append(escape(virtualFile.getPath())).append("</font>");
            }
            List<MondSymbol> symbols = MondModuleIndex.exportedSymbols(module);
            html.append("<hr><b>Exports</b>");
            if (symbols.isEmpty()) {
                html.append("<br><i>none</i>");
                continue;
            }
            html.append("<ul>");
            int limit = Math.min(symbols.size(), 50);
            for (int i = 0; i < limit; i++) {
                MondSymbol symbol = symbols.get(i);
                html.append("<li>").append(escape(describe(symbol))).append("</li>");
            }
            html.append("</ul>");
            if (symbols.size() > limit) {
                html.append("<i>... and ").append(symbols.size() - limit).append(" more</i>");
            }
        }
        return html.toString();
    }

    private static @NotNull String describe(@NotNull MondSymbol symbol) {
        return switch (symbol.kind()) {
            case FUNCTION, SEQ, UDO -> "fun " + symbol.name();
            case CONST -> "const " + symbol.name();
            default -> symbol.name();
        };
    }

    private static @Nullable String signature(@NotNull PsiElement declaration) {
        var type = declaration.getNode().getElementType();
        String name = MondUtil.nameOf(declaration);
        if (name == null || name.isBlank()) {
            return null;
        }
        if (type == MondTypes.FUNCTION_DECLARATION) {
            return "fun " + name + parametersOf(((MondFunctionDeclaration) declaration).getParameterList());
        }
        if (type == MondTypes.SEQ_DECLARATION) {
            return "seq " + name + parametersOf(((MondSeqDeclaration) declaration).getParameterList());
        }
        if (type == MondTypes.UDO_DECLARATION) {
            return "udo " + name + parametersOf(((MondUdoDeclaration) declaration).getParameterList());
        }
        if (type == MondTypes.CONST_DECLARATION) {
            String text = declaration.getText();
            int cut = indexOfAny(text, "=", ";");
            return cut > 0 ? text.substring(0, cut).trim() : text.trim();
        }
        if (type == MondTypes.VAR_DECLARATION) {
            String text = declaration.getText();
            int cut = indexOfAny(text, "=", ";");
            return cut > 0 ? text.substring(0, cut).trim() : text.trim();
        }
        if (type == MondTypes.PARAMETER) {
            return "parameter " + name;
        }
        return name;
    }

    private static @NotNull String parametersOf(@Nullable MondParameterList parameters) {
        if (parameters == null) {
            return "()";
        }
        String text = parameters.getText();
        return text.isBlank() ? "()" : text;
    }

    private static @NotNull List<String> parameterDescriptions(@NotNull PsiElement declaration) {
        List<String> result = new ArrayList<>();
        MondParameterList parameters = null;
        if (declaration instanceof MondFunctionDeclaration function) {
            parameters = function.getParameterList();
        } else if (declaration instanceof MondSeqDeclaration seq) {
            parameters = seq.getParameterList();
        } else if (declaration instanceof MondUdoDeclaration udo) {
            parameters = udo.getParameterList();
        }
        if (parameters == null) {
            return result;
        }
        for (MondParameter parameter : parameters.getParameterList()) {
            String name = MondUtil.nameOf(parameter);
            if (name != null) {
                result.add(name);
            }
        }
        return result;
    }

    private static @Nullable String leadingComment(@NotNull PsiElement declaration) {
        List<String> comments = new ArrayList<>();
        PsiElement sibling = statementAnchor(declaration).getPrevSibling();
        while (sibling != null) {
            if (sibling instanceof PsiComment) {
                comments.add(0, commentText((PsiComment) sibling));
                sibling = sibling.getPrevSibling();
                continue;
            }
            if (sibling.getText().isBlank()) {
                sibling = sibling.getPrevSibling();
                continue;
            }
            break;
        }
        if (comments.isEmpty()) {
            return null;
        }
        return String.join("\n", comments);
    }

    /**
     * Climbs through statement wrappers so that comments written above `export`/`@decorator`
     * are still attributed to the declaration below them.
     */
    private static @NotNull PsiElement statementAnchor(@NotNull PsiElement declaration) {
        PsiElement anchor = declaration;
        PsiElement parent = anchor.getParent();
        while (parent != null && parent.getNode() != null) {
            var type = parent.getNode().getElementType();
            if (type != MondTypes.STATEMENT && type != MondTypes.EXPORT_STATEMENT
                    && type != MondTypes.DECORATOR_STATEMENT) {
                break;
            }
            anchor = parent;
            parent = anchor.getParent();
        }
        return anchor;
    }

    private static @NotNull String commentText(@NotNull PsiComment comment) {
        String text = comment.getText();
        if (text.startsWith("//")) {
            return text.substring(2).trim();
        }
        if (text.startsWith("/*")) {
            String body = text.substring(2, Math.max(2, text.length() - 2));
            StringBuilder result = new StringBuilder();
            for (String line : body.split("\\R")) {
                String trimmed = line.trim();
                if (trimmed.startsWith("*")) {
                    trimmed = trimmed.substring(1).trim();
                }
                if (!trimmed.isEmpty()) {
                    if (!result.isEmpty()) {
                        result.append('\n');
                    }
                    result.append(trimmed);
                }
            }
            return result.toString();
        }
        return text;
    }

    private static boolean isExported(@NotNull PsiElement declaration) {
        PsiElement current = declaration.getParent();
        int depth = 0;
        while (current != null && !(current instanceof PsiFile) && depth++ < 5) {
            var type = current.getNode() == null ? null : current.getNode().getElementType();
            if (type == MondTypes.EXPORT_STATEMENT) {
                return true;
            }
            if (type == MondTypes.DECORATOR_STATEMENT) {
                for (PsiElement child : current.getChildren()) {
                    if (child.getNode() != null && child.getNode().getElementType() == MondTypes.EXPORT) {
                        return true;
                    }
                }
            }
            current = current.getParent();
        }
        return false;
    }

    private static int indexOfAny(@NotNull String text, @NotNull String... needles) {
        int result = -1;
        for (String needle : needles) {
            int index = text.indexOf(needle);
            if (index >= 0 && (result < 0 || index < result)) {
                result = index;
            }
        }
        return result;
    }

    private static @NotNull String escape(@NotNull String text) {
        return StringUtil.escapeXmlEntities(text);
    }
}
