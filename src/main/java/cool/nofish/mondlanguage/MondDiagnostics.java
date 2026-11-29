package cool.nofish.mondlanguage;

import com.intellij.lang.annotation.HighlightSeverity;
import com.intellij.psi.PsiElement;
import org.jetbrains.annotations.NotNull;

public final class MondDiagnostics {
    private MondDiagnostics() {
    }

    public enum Kind {
        DUPLICATE_DECLARATION,
        DUPLICATE_PARAMETER,
        MODULE_NOT_FOUND,
        UNRESOLVED_DECORATOR,
        UNRESOLVED_REQUIRE,
        UNDEFINED_VARIABLE,
        CONST_REASSIGNMENT,
        READONLY_ASSIGNMENT,
        INVALID_LVALUE,
        INVALID_IMPORT_BINDING,
        ILLEGAL_EXPORT,
        MULTIPLE_DESTRUCT_SLICES,
        BAD_FOR_INITIALIZER,
        UNRESOLVED_JUMP,
        YIELD_IN_FUNCTION,
        DUPLICATE_CASE,
        DUPLICATE_DEFAULT,
        NON_CONSTANT_CASE,
        SWITCH_EXPR_MISSING_DISCARD,
        SWITCH_ARM_AFTER_DISCARD,
        DISCARD_WITH_GUARD,
        DECORATOR_NOT_CALLABLE,
        INVALID_DECORATOR_TARGET,
        UDO_ARITY,
        UDO_ELLIPSIS,
        BUILTIN_OPERATOR_OVERRIDE,
        UNUSED_BINDING
    }

    public record Diagnostic(@NotNull Kind kind, @NotNull PsiElement element, @NotNull String message) {
        @NotNull
        public String id() {
            return kind.name();
        }

        @NotNull
        public HighlightSeverity severity() {
            return switch (kind) {
                case UNDEFINED_VARIABLE, CONST_REASSIGNMENT, READONLY_ASSIGNMENT, INVALID_LVALUE -> HighlightSeverity.ERROR;
                default -> HighlightSeverity.WARNING;
            };
        }
    }

    public static Diagnostic duplicateDeclaration(PsiElement element, String name) {
        return new Diagnostic(Kind.DUPLICATE_DECLARATION, element, "Duplicate declaration: '" + name + "'");
    }

    public static Diagnostic duplicateParameter(PsiElement element, String name) {
        return new Diagnostic(Kind.DUPLICATE_PARAMETER, element, "Duplicate parameter: '" + name + "'");
    }

    public static Diagnostic moduleNotFound(PsiElement element, String name) {
        return new Diagnostic(Kind.MODULE_NOT_FOUND, element, "Module '" + name + "' not found");
    }

    public static Diagnostic unresolvedDecorator(PsiElement element, String name) {
        return new Diagnostic(Kind.UNRESOLVED_DECORATOR, element, "Unresolved decorator: '" + name + "'");
    }

    public static Diagnostic unresolvedRequire(PsiElement element, String name) {
        return new Diagnostic(Kind.UNRESOLVED_REQUIRE, element, "Module '" + name + "' not found");
    }

    public static Diagnostic undefinedVariable(PsiElement element, String name) {
        return new Diagnostic(Kind.UNDEFINED_VARIABLE, element, "Undefined variable: '" + name + "'");
    }

    public static Diagnostic constReassignment(PsiElement element, String name) {
        return new Diagnostic(Kind.CONST_REASSIGNMENT, element, "Cannot assign to const '" + name + "'");
    }

    public static Diagnostic readonlyAssignment(PsiElement element, String name) {
        return new Diagnostic(Kind.READONLY_ASSIGNMENT, element,
                "Cannot modify '" + name + "' because it is readonly");
    }

    public static Diagnostic invalidLvalue(PsiElement element) {
        return new Diagnostic(Kind.INVALID_LVALUE, element, "The left side of an assignment must be storable");
    }

    public static Diagnostic invalidImportBinding(PsiElement element, String name) {
        return new Diagnostic(Kind.INVALID_IMPORT_BINDING, element, "Invalid import binding name: '" + name + "'");
    }

    public static Diagnostic illegalExport(PsiElement element) {
        return new Diagnostic(Kind.ILLEGAL_EXPORT, element,
                "Only top-level const, fun and seq declarations can be exported");
    }

    public static Diagnostic multipleDestructSlices(PsiElement element) {
        return new Diagnostic(Kind.MULTIPLE_DESTRUCT_SLICES, element,
                "Multiple destructuring slices are not allowed");
    }

    public static Diagnostic badForInitializer(PsiElement element) {
        return new Diagnostic(Kind.BAD_FOR_INITIALIZER, element, "Invalid for-loop initializer");
    }

    public static Diagnostic unresolvedJump(PsiElement element, String name) {
        return new Diagnostic(Kind.UNRESOLVED_JUMP, element, "'" + name + "' outside of a loop or switch");
    }

    public static Diagnostic yieldInFunction(PsiElement element) {
        return new Diagnostic(Kind.YIELD_IN_FUNCTION, element, "'yield' is only allowed inside a seq");
    }

    public static Diagnostic duplicateCase(PsiElement element, String label) {
        return new Diagnostic(Kind.DUPLICATE_CASE, element, "Duplicate case: '" + label + "'");
    }

    public static Diagnostic duplicateDefault(PsiElement element) {
        return new Diagnostic(Kind.DUPLICATE_DEFAULT, element, "Only one default case is allowed");
    }

    public static Diagnostic nonConstantCase(PsiElement element) {
        return new Diagnostic(Kind.NON_CONSTANT_CASE, element, "Case label must be a constant");
    }

    public static Diagnostic switchExprMissingDiscard(PsiElement element) {
        return new Diagnostic(Kind.SWITCH_EXPR_MISSING_DISCARD, element,
                "Switch expression requires a final '_' discard arm");
    }

    public static Diagnostic switchArmAfterDiscard(PsiElement element) {
        return new Diagnostic(Kind.SWITCH_ARM_AFTER_DISCARD, element,
                "No arm may follow the '_' discard arm");
    }

    public static Diagnostic discardWithGuard(PsiElement element) {
        return new Diagnostic(Kind.DISCARD_WITH_GUARD, element, "The discard arm cannot have a guard");
    }

    public static Diagnostic decoratorNotCallable(PsiElement element, String name) {
        return new Diagnostic(Kind.DECORATOR_NOT_CALLABLE, element, "Decorator '" + name + "' must be callable");
    }

    public static Diagnostic invalidDecoratorTarget(PsiElement element) {
        return new Diagnostic(Kind.INVALID_DECORATOR_TARGET, element,
                "Decorators are only allowed on var, fun and seq declarations");
    }

    public static Diagnostic udoArity(PsiElement element) {
        return new Diagnostic(Kind.UDO_ARITY, element, "An operator must take exactly one or two parameters");
    }

    public static Diagnostic udoEllipsis(PsiElement element) {
        return new Diagnostic(Kind.UDO_ELLIPSIS, element, "Ellipsis parameters are not allowed in operators");
    }

    public static Diagnostic builtinOperatorOverride(PsiElement element, String name) {
        return new Diagnostic(Kind.BUILTIN_OPERATOR_OVERRIDE, element,
                "Built-in operator '" + name + "' cannot be overridden");
    }

    public static Diagnostic unusedBinding(PsiElement element, String name) {
        return new Diagnostic(Kind.UNUSED_BINDING, element, "Unused symbol: '" + name + "'");
    }
}
