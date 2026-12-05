package cool.nofish.mondlanguage

import com.intellij.lang.annotation.HighlightSeverity
import com.intellij.psi.PsiElement
import org.jetbrains.annotations.NotNull
import java.util.Objects

object MondDiagnostics {
    enum class Kind {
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

    class Diagnostic(
        private val kindValue: Kind,
        private val elementValue: PsiElement,
        private val messageValue: String
    ) {
        @NotNull
        fun kind(): Kind = kindValue

        @NotNull
        fun element(): PsiElement = elementValue

        @NotNull
        fun message(): String = messageValue

        @NotNull
        fun id(): String = kindValue.name

        @NotNull
        fun severity(): HighlightSeverity = when (kindValue) {
            Kind.UNDEFINED_VARIABLE, Kind.CONST_REASSIGNMENT, Kind.READONLY_ASSIGNMENT, Kind.INVALID_LVALUE ->
                HighlightSeverity.ERROR

            else -> HighlightSeverity.WARNING
        }

        override fun equals(other: Any?): Boolean {
            if (this === other) return true
            if (other !is Diagnostic) return false
            return kindValue == other.kindValue
                    && elementValue == other.elementValue
                    && messageValue == other.messageValue
        }

        override fun hashCode(): Int = Objects.hash(kindValue, elementValue, messageValue)

        override fun toString(): String =
            "Diagnostic[kind=$kindValue, element=$elementValue, message=$messageValue]"
    }

    @JvmStatic
    fun duplicateDeclaration(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.DUPLICATE_DECLARATION, element, MondI18n.message("diagnostic.duplicate.declaration", name))

    @JvmStatic
    fun duplicateParameter(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.DUPLICATE_PARAMETER, element, MondI18n.message("diagnostic.duplicate.parameter", name))

    @JvmStatic
    fun moduleNotFound(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.MODULE_NOT_FOUND, element, MondI18n.message("diagnostic.module.not.found", name))

    @JvmStatic
    fun unresolvedDecorator(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.UNRESOLVED_DECORATOR, element, MondI18n.message("diagnostic.unresolved.decorator", name))

    @JvmStatic
    fun unresolvedRequire(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.UNRESOLVED_REQUIRE, element, MondI18n.message("diagnostic.module.not.found", name))

    @JvmStatic
    fun undefinedVariable(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.UNDEFINED_VARIABLE, element, MondI18n.message("diagnostic.undefined.variable", name))

    @JvmStatic
    fun constReassignment(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.CONST_REASSIGNMENT, element, MondI18n.message("diagnostic.const.reassignment", name))

    @JvmStatic
    fun readonlyAssignment(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.READONLY_ASSIGNMENT, element, MondI18n.message("diagnostic.readonly.assignment", name))

    @JvmStatic
    fun invalidLvalue(element: PsiElement): Diagnostic =
        Diagnostic(Kind.INVALID_LVALUE, element, MondI18n.message("diagnostic.invalid.lvalue"))

    @JvmStatic
    fun invalidImportBinding(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.INVALID_IMPORT_BINDING, element, MondI18n.message("diagnostic.invalid.import.binding", name))

    @JvmStatic
    fun illegalExport(element: PsiElement): Diagnostic =
        Diagnostic(Kind.ILLEGAL_EXPORT, element, MondI18n.message("diagnostic.illegal.export"))

    @JvmStatic
    fun multipleDestructSlices(element: PsiElement): Diagnostic =
        Diagnostic(Kind.MULTIPLE_DESTRUCT_SLICES, element, MondI18n.message("diagnostic.multiple.destruct.slices"))

    @JvmStatic
    fun badForInitializer(element: PsiElement): Diagnostic =
        Diagnostic(Kind.BAD_FOR_INITIALIZER, element, MondI18n.message("diagnostic.bad.for.initializer"))

    @JvmStatic
    fun unresolvedJump(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.UNRESOLVED_JUMP, element, MondI18n.message("diagnostic.unresolved.jump", name))

    @JvmStatic
    fun yieldInFunction(element: PsiElement): Diagnostic =
        Diagnostic(Kind.YIELD_IN_FUNCTION, element, MondI18n.message("diagnostic.yield.in.function"))

    @JvmStatic
    fun duplicateCase(element: PsiElement, label: String): Diagnostic =
        Diagnostic(Kind.DUPLICATE_CASE, element, MondI18n.message("diagnostic.duplicate.case", label))

    @JvmStatic
    fun duplicateDefault(element: PsiElement): Diagnostic =
        Diagnostic(Kind.DUPLICATE_DEFAULT, element, MondI18n.message("diagnostic.duplicate.default"))

    @JvmStatic
    fun nonConstantCase(element: PsiElement): Diagnostic =
        Diagnostic(Kind.NON_CONSTANT_CASE, element, MondI18n.message("diagnostic.non.constant.case"))

    @JvmStatic
    fun switchExprMissingDiscard(element: PsiElement): Diagnostic =
        Diagnostic(Kind.SWITCH_EXPR_MISSING_DISCARD, element, MondI18n.message("diagnostic.switch.missing.discard"))

    @JvmStatic
    fun switchArmAfterDiscard(element: PsiElement): Diagnostic =
        Diagnostic(Kind.SWITCH_ARM_AFTER_DISCARD, element, MondI18n.message("diagnostic.switch.arm.after.discard"))

    @JvmStatic
    fun discardWithGuard(element: PsiElement): Diagnostic =
        Diagnostic(Kind.DISCARD_WITH_GUARD, element, MondI18n.message("diagnostic.discard.with.guard"))

    @JvmStatic
    fun decoratorNotCallable(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.DECORATOR_NOT_CALLABLE, element, MondI18n.message("diagnostic.decorator.not.callable", name))

    @JvmStatic
    fun invalidDecoratorTarget(element: PsiElement): Diagnostic =
        Diagnostic(Kind.INVALID_DECORATOR_TARGET, element, MondI18n.message("diagnostic.invalid.decorator.target"))

    @JvmStatic
    fun udoArity(element: PsiElement): Diagnostic =
        Diagnostic(Kind.UDO_ARITY, element, MondI18n.message("diagnostic.udo.arity"))

    @JvmStatic
    fun udoEllipsis(element: PsiElement): Diagnostic =
        Diagnostic(Kind.UDO_ELLIPSIS, element, MondI18n.message("diagnostic.udo.ellipsis"))

    @JvmStatic
    fun builtinOperatorOverride(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.BUILTIN_OPERATOR_OVERRIDE, element, MondI18n.message("diagnostic.builtin.operator.override", name))

    @JvmStatic
    fun unusedBinding(element: PsiElement, name: String): Diagnostic =
        Diagnostic(Kind.UNUSED_BINDING, element, MondI18n.message("diagnostic.unused.binding", name))
}
