package cool.nofish.mondlanguage.completion;

import com.intellij.openapi.util.Key;
import com.intellij.psi.PsiComment;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiWhiteSpace;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.util.CachedValue;
import com.intellij.psi.util.CachedValueProvider;
import com.intellij.psi.util.CachedValuesManager;
import com.intellij.psi.util.PsiModificationTracker;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.MondModuleIndex;
import cool.nofish.mondlanguage.MondScopeResolver;
import cool.nofish.mondlanguage.MondSymbol;
import cool.nofish.mondlanguage.MondUtil;
import cool.nofish.mondlanguage.psi.MondArrowExpression;
import cool.nofish.mondlanguage.psi.MondConstBinding;
import cool.nofish.mondlanguage.psi.MondDecorator;
import cool.nofish.mondlanguage.psi.MondExpressionStatement;
import cool.nofish.mondlanguage.psi.MondFunctionExpression;
import cool.nofish.mondlanguage.psi.MondObjectEntry;
import cool.nofish.mondlanguage.psi.MondObjectInitializer;
import cool.nofish.mondlanguage.psi.MondReturnStatement;
import cool.nofish.mondlanguage.psi.MondTypes;
import cool.nofish.mondlanguage.psi.MondVarBinding;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;

/**
 * Best-effort shape of a value, used for {@code obj.} member completion and resolution.
 *
 * <p>Mond is dynamically typed, so only what is written in the current file is followed: object literals,
 * variables initialised from other objects, prototypes attached with {@code setPrototype} /
 * {@code setPrototypeAndLock}, factory functions and {@code __call} objects. Recursion is bounded and
 * cycle-safe; anything else degrades to the universal value members instead of guessing.
 */
public final class MondObjectShape {
    /**
     * Fields of the value together with the element to navigate to. {@link #fields()} is derived from the
     * keys, so completion and go-to-declaration always agree on the same set.
     */
    public record Shape(@NotNull Map<String, PsiElement> declarations,
                        @NotNull MondLibrarySymbols.ValueKind kind) {
        @NotNull
        public Set<String> fields() {
            return declarations.keySet();
        }

        static Shape empty(@NotNull MondLibrarySymbols.ValueKind kind) {
            return new Shape(Map.of(), kind);
        }
    }

    private static final Key<CachedValue<Shape>> SHAPE_KEY = new Key<>("mond.objectShape");
    private static final int MAX_DEPTH = 3;
    private static final Set<String> PROTOTYPE_METHODS = Set.of("setPrototype", "setPrototypeAndLock");

    private MondObjectShape() {
    }

    @NotNull
    public static Shape of(@Nullable PsiElement qualifier) {
        if (qualifier == null || qualifier.getNode() == null) {
            return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN);
        }
        return shapeOfLeaf(qualifier, 0);
    }

    @NotNull
    private static Shape shapeOfLeaf(@NotNull PsiElement leaf, int depth) {
        IElementType type = leaf.getNode().getElementType();
        if (type == MondTypes.NUMBER) return Shape.empty(MondLibrarySymbols.ValueKind.NUMBER);
        if (type == MondTypes.STRING) return Shape.empty(MondLibrarySymbols.ValueKind.STRING);
        if (type == MondTypes.TRUE || type == MondTypes.FALSE) {
            return Shape.empty(MondLibrarySymbols.ValueKind.BOOL);
        }
        if (type != MondTypes.IDENTIFIER || depth > MAX_DEPTH) {
            return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN);
        }

        Map<String, PsiElement> declarations = new LinkedHashMap<>();
        MondLibrarySymbols.ValueKind kind = MondLibrarySymbols.ValueKind.UNKNOWN;
        for (MondSymbol symbol : MondScopeResolver.resolve(leaf, leaf.getText())) {
            Shape shape = switch (symbol.kind()) {
                case VAR, CONST -> shapeOfDeclaration(symbol.target(), depth + 1, new LinkedHashSet<>());
                case FUNCTION, SEQ, UDO -> Shape.empty(MondLibrarySymbols.ValueKind.FUNCTION);
                case MODULE -> Shape.empty(MondLibrarySymbols.ValueKind.OBJECT);
                case BUILTIN -> MondLibrarySymbols.isNamespace(leaf.getText())
                        ? Shape.empty(MondLibrarySymbols.ValueKind.OBJECT)
                        : Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN);
                default -> Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN);
            };
            merge(declarations, shape);
            kind = merge(kind, shape.kind());
        }
        return new Shape(declarations, kind);
    }

    @NotNull
    private static Shape shapeOfDeclaration(@Nullable PsiElement declaration, int depth,
                                            @NotNull Set<PsiElement> visited) {
        if (declaration == null || depth > MAX_DEPTH || !visited.add(declaration)) {
            return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN);
        }
        if (declaration.getNode() == null) return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN);
        IElementType type = declaration.getNode().getElementType();
        if (type == MondTypes.FUNCTION_DECLARATION || type == MondTypes.SEQ_DECLARATION
                || type == MondTypes.UDO_DECLARATION) {
            return Shape.empty(MondLibrarySymbols.ValueKind.FUNCTION);
        }
        return CachedValuesManager.getManager(declaration.getProject()).getCachedValue(declaration, SHAPE_KEY,
                () -> CachedValueProvider.Result.create(
                        computeShapeOfDeclaration(declaration, depth, visited),
                        PsiModificationTracker.MODIFICATION_COUNT), false);
    }

    @NotNull
    private static Shape computeShapeOfDeclaration(@NotNull PsiElement declaration, int depth,
                                                   @NotNull Set<PsiElement> visited) {
        PsiElement initializer = initializerOf(declaration);
        if (initializer == null) return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN);
        Shape base = shapeOfInitializer(initializer, depth, visited);
        if (base.kind() != MondLibrarySymbols.ValueKind.OBJECT) return base;

        Map<String, PsiElement> declarations = new LinkedHashMap<>(base.declarations());
        prototypeFields(declaration, depth, visited, declarations);
        return new Shape(declarations, MondLibrarySymbols.ValueKind.OBJECT);
    }

    @Nullable
    private static PsiElement initializerOf(@NotNull PsiElement declaration) {
        if (declaration instanceof MondVarBinding binding) return binding.getExpression();
        if (declaration instanceof MondConstBinding binding) return binding.getExpression();
        return null;
    }

    @NotNull
    private static Shape shapeOfInitializer(@Nullable PsiElement expression, int depth,
                                            @NotNull Set<PsiElement> visited) {
        if (expression == null || expression.getNode() == null) {
            return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN);
        }
        List<PsiElement> leaves = visibleLeaves(expression);
        if (leaves.isEmpty()) return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN);

        IElementType first = leaves.get(0).getNode().getElementType();
        MondObjectInitializer object = PsiTreeUtil.findChildOfType(expression, MondObjectInitializer.class);
        if (first == MondTypes.LBRACE && object != null) {
            return new Shape(declarationsOf(object), MondLibrarySymbols.ValueKind.OBJECT);
        }
        if (first == MondTypes.LBRACKET) return Shape.empty(MondLibrarySymbols.ValueKind.ARRAY);
        if (first == MondTypes.NUMBER) return Shape.empty(MondLibrarySymbols.ValueKind.NUMBER);
        if (first == MondTypes.STRING) return Shape.empty(MondLibrarySymbols.ValueKind.STRING);
        if (first == MondTypes.TRUE || first == MondTypes.FALSE) {
            return Shape.empty(MondLibrarySymbols.ValueKind.BOOL);
        }
        if (PsiTreeUtil.findChildOfType(expression, MondFunctionExpression.class) != null
                || PsiTreeUtil.findChildOfType(expression, MondArrowExpression.class) != null) {
            return Shape.empty(MondLibrarySymbols.ValueKind.FUNCTION);
        }
        if (first == MondTypes.IDENTIFIER && leaves.size() >= 2
                && leaves.get(1).getNode().getElementType() == MondTypes.LPAREN) {
            return shapeOfCall(expression, leaves.get(0).getText(), depth, visited);
        }
        if (first == MondTypes.IDENTIFIER && leaves.size() == 1) {
            return shapeOfLeaf(leaves.get(0), depth + 1);
        }
        return Shape.empty(MondLibrarySymbols.ValueKind.UNKNOWN);
    }

    /** Shape returned by a factory function or by an object that defines {@code __call}. */
    @NotNull
    private static Shape shapeOfCall(@NotNull PsiElement expression, @NotNull String callee, int depth,
                                     @NotNull Set<PsiElement> visited) {
        Map<String, PsiElement> declarations = new LinkedHashMap<>();
        MondLibrarySymbols.ValueKind kind = MondLibrarySymbols.ValueKind.UNKNOWN;
        for (MondSymbol symbol : MondScopeResolver.resolve(expression, callee)) {
            PsiElement target = symbol.target();
            if (target == null || target.getNode() == null) continue;
            if (target.getNode().getElementType() == MondTypes.FUNCTION_DECLARATION) {
                Shape shape = returnShape(target, depth + 1, visited);
                merge(declarations, shape);
                kind = merge(kind, shape.kind());
                continue;
            }
            PsiElement initializer = initializerOf(target);
            if (initializer == null) continue;
            MondObjectInitializer object = PsiTreeUtil.findChildOfType(initializer, MondObjectInitializer.class);
            if (object == null) continue;
            for (MondObjectEntry entry : object.getObjectEntryList()) {
                PsiElement keyLeaf = keyLeafOf(entry);
                if (keyLeaf == null || !"__call".equals(keyText(keyLeaf))) continue;
                Shape shape = returnShape(entry, depth + 1, visited);
                merge(declarations, shape);
                kind = merge(kind, shape.kind());
            }
        }
        if (declarations.isEmpty()) return Shape.empty(kind);
        return new Shape(declarations, MondLibrarySymbols.ValueKind.OBJECT);
    }

    @NotNull
    private static Shape returnShape(@NotNull PsiElement owner, int depth, @NotNull Set<PsiElement> visited) {
        Map<String, PsiElement> declarations = new LinkedHashMap<>();
        MondLibrarySymbols.ValueKind kind = MondLibrarySymbols.ValueKind.UNKNOWN;
        for (MondReturnStatement statement : PsiTreeUtil.findChildrenOfType(owner, MondReturnStatement.class)) {
            Shape shape = shapeOfInitializer(statement.getExpression(), depth + 1, visited);
            merge(declarations, shape);
            kind = merge(kind, shape.kind());
        }
        if (declarations.isEmpty()) return Shape.empty(kind);
        return new Shape(declarations, MondLibrarySymbols.ValueKind.OBJECT);
    }

    @NotNull
    private static Map<String, PsiElement> declarationsOf(@NotNull MondObjectInitializer initializer) {
        Map<String, PsiElement> declarations = new LinkedHashMap<>();
        for (MondObjectEntry entry : initializer.getObjectEntryList()) {
            PsiElement keyLeaf = keyLeafOf(entry);
            if (keyLeaf == null) continue;
            declarations.putIfAbsent(keyText(keyLeaf), keyLeaf);
        }
        return declarations;
    }

    /**
     * Fields merged in through {@code obj.setPrototype(proto)} / {@code obj.setPrototypeAndLock({...})}
     * statements in the same scope.
     */
    private static void prototypeFields(@NotNull PsiElement declaration, int depth,
                                        @NotNull Set<PsiElement> visited,
                                        @NotNull Map<String, PsiElement> declarations) {
        String name = MondUtil.nameOf(declaration);
        if (name == null || depth > MAX_DEPTH) return;
        PsiElement scope = MondScopeResolver.scopeOf(declaration.getParent());
        if (scope == null) return;
        int declarationOffset = declaration.getTextRange() == null ? -1 : declaration.getTextRange().getStartOffset();
        for (MondExpressionStatement statement : PsiTreeUtil.findChildrenOfType(scope,
                MondExpressionStatement.class)) {
            if (!sameScope(statement, scope)) continue;
            if (declarationOffset >= 0 && statement.getTextRange() != null
                    && statement.getTextRange().getStartOffset() < declarationOffset) {
                continue;
            }
            List<PsiElement> leaves = visibleLeaves(statement);
            if (leaves.size() < 6) continue;
            if (leaves.get(0).getNode().getElementType() != MondTypes.IDENTIFIER
                    || !name.equals(leaves.get(0).getText())) {
                continue;
            }
            if (leaves.get(1).getNode().getElementType() != MondTypes.DOT
                    || leaves.get(2).getNode().getElementType() != MondTypes.IDENTIFIER
                    || !PROTOTYPE_METHODS.contains(leaves.get(2).getText())) {
                continue;
            }
            MondObjectInitializer object = PsiTreeUtil.findChildOfType(statement, MondObjectInitializer.class);
            if (object != null) {
                declarations.putAll(declarationsOf(object));
                continue;
            }
            if (leaves.size() >= 7 && leaves.get(4).getNode().getElementType() == MondTypes.IDENTIFIER
                    && leaves.get(5).getNode().getElementType() == MondTypes.RPAREN) {
                merge(declarations, shapeOfLeaf(leaves.get(4), depth + 1));
            }
        }
    }

    private static boolean sameScope(@NotNull PsiElement element, @NotNull PsiElement scope) {
        PsiElement owner = MondScopeResolver.scopeOf(element);
        return owner == scope || (scope instanceof PsiFile && owner instanceof PsiFile);
    }

    /**
     * Key token of an object entry, skipping decorators and the {@code fun}/{@code seq} prefix of method
     * shorthand entries.
     */
    @Nullable
    private static PsiElement keyLeafOf(@NotNull MondObjectEntry entry) {
        int start = entry.getTextRange() == null ? -1 : entry.getTextRange().getStartOffset();
        int afterDecorators = start;
        List<MondDecorator> decorators = entry.getDecoratorList();
        if (!decorators.isEmpty()) {
            PsiElement last = decorators.get(decorators.size() - 1);
            if (last.getTextRange() != null) afterDecorators = last.getTextRange().getEndOffset();
        }
        for (PsiElement leaf : visibleLeaves(entry)) {
            if (leaf.getTextRange() == null || leaf.getTextRange().getStartOffset() < afterDecorators) continue;
            IElementType type = leaf.getNode().getElementType();
            if (type == MondTypes.FUN || type == MondTypes.SEQ) continue;
            if (type == MondTypes.IDENTIFIER || type == MondTypes.STRING) return leaf;
            return null;
        }
        return null;
    }

    @NotNull
    private static String keyText(@NotNull PsiElement keyLeaf) {
        return keyLeaf.getNode().getElementType() == MondTypes.STRING
                ? MondModuleIndex.normalizeModuleName(keyLeaf.getText())
                : keyLeaf.getText();
    }

    /**
     * Visible leaves of an element in document order, whitespace and comments excluded. The completion
     * grammar flattens postfix expressions, so token walking is the only reliable way to inspect them.
     */
    @NotNull
    private static List<PsiElement> visibleLeaves(@NotNull PsiElement root) {
        List<PsiElement> result = new ArrayList<>();
        collectLeaves(root, result);
        return result;
    }

    private static void collectLeaves(@NotNull PsiElement element, @NotNull List<PsiElement> out) {
        for (PsiElement child = element.getFirstChild(); child != null; child = child.getNextSibling()) {
            if (child instanceof PsiWhiteSpace || child instanceof PsiComment) continue;
            if (child.getFirstChild() == null) {
                if (child.getNode() != null) out.add(child);
                continue;
            }
            collectLeaves(child, out);
        }
    }

    private static void merge(@NotNull Map<String, PsiElement> target, @NotNull Shape shape) {
        shape.declarations().forEach(target::putIfAbsent);
    }

    @NotNull
    private static MondLibrarySymbols.ValueKind merge(@NotNull MondLibrarySymbols.ValueKind left,
                                                      @NotNull MondLibrarySymbols.ValueKind right) {
        return left == MondLibrarySymbols.ValueKind.UNKNOWN ? right : left;
    }
}
