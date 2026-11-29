package cool.nofish.mondlanguage;

import com.intellij.openapi.editor.colors.TextAttributesKey;
import com.intellij.openapi.fileTypes.SyntaxHighlighter;
import com.intellij.openapi.options.colors.AttributesDescriptor;
import com.intellij.openapi.options.colors.ColorDescriptor;
import com.intellij.openapi.options.colors.ColorSettingsPage;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import javax.swing.Icon;
import java.util.Map;

public class MondColorSettingsPage implements ColorSettingsPage {
    private static final AttributesDescriptor[] DESCRIPTORS = {
            new AttributesDescriptor("Keywords", MondSyntaxHighlighter.KEYWORD),
            new AttributesDescriptor("Constants", MondSyntaxHighlighter.CONSTANT),
            new AttributesDescriptor("Numbers", MondSyntaxHighlighter.NUMBER),
            new AttributesDescriptor("Strings", MondSyntaxHighlighter.STRING),
            new AttributesDescriptor("Line comments", MondSyntaxHighlighter.LINE_COMMENT),
            new AttributesDescriptor("Block comments", MondSyntaxHighlighter.BLOCK_COMMENT),
            new AttributesDescriptor("Operators", MondSyntaxHighlighter.OPERATOR),
            new AttributesDescriptor("Braces", MondSyntaxHighlighter.BRACES),
            new AttributesDescriptor("Brackets", MondSyntaxHighlighter.BRACKETS),
            new AttributesDescriptor("Parentheses", MondSyntaxHighlighter.PARENTHESES),
            new AttributesDescriptor("Comma", MondSyntaxHighlighter.COMMA),
            new AttributesDescriptor("Semicolon", MondSyntaxHighlighter.SEMICOLON),
            new AttributesDescriptor("Identifiers", MondSyntaxHighlighter.IDENTIFIER),
            new AttributesDescriptor("Local variables", MondSyntaxHighlighter.LOCAL_VARIABLE),
            new AttributesDescriptor("Parameters", MondSyntaxHighlighter.PARAMETER),
            new AttributesDescriptor("Imported symbols", MondSyntaxHighlighter.IMPORT_BINDING),
            new AttributesDescriptor("Constant declarations", MondSyntaxHighlighter.CONST_DECLARATION),
            new AttributesDescriptor("Built-in functions", MondSyntaxHighlighter.BUILTIN),
            new AttributesDescriptor("Decorators", MondSyntaxHighlighter.DECORATOR),
            new AttributesDescriptor("Host globals", MondSyntaxHighlighter.HOST_GLOBAL)
    };

    private static final Map<String, TextAttributesKey> TAGS = Map.of(
            "local", MondSyntaxHighlighter.LOCAL_VARIABLE,
            "param", MondSyntaxHighlighter.PARAMETER,
            "imported", MondSyntaxHighlighter.IMPORT_BINDING,
            "const", MondSyntaxHighlighter.CONST_DECLARATION,
            "builtin", MondSyntaxHighlighter.BUILTIN,
            "decorator", MondSyntaxHighlighter.DECORATOR,
            "host", MondSyntaxHighlighter.HOST_GLOBAL
    );

    @Nullable
    @Override
    public Icon getIcon() {
        return MondIcons.FILE;
    }

    @NotNull
    @Override
    public SyntaxHighlighter getHighlighter() {
        return new MondSyntaxHighlighter();
    }

    @NotNull
    @Override
    public String getDemoText() {
        return "// Mond language demo\n"
                + "import <imported>Utilities</imported>;\n"
                + "const <const>limit</const> = 10;\n"
                + "var <local>numbers</local> = [1, 2, 3,];\n"
                + "var <local>config</local> = { name: \"mond\", version: 1 };\n"
                + "@<decorator>decorate</decorator>\n"
                + "fun sum(<param>a</param>, <param>b</param>) -> <param>a</param> + <param>b</param>;\n"
                + "<host>console</host>.<builtin>printLn</builtin>(<local>limit</local>);\n"
                + "foreach (var <local>item</local> in <local>numbers</local>) {\n"
                + "    <builtin>print</builtin>(<local>item</local>);\n"
                + "}\n";
    }

    @Nullable
    @Override
    public Map<String, TextAttributesKey> getAdditionalHighlightingTagToDescriptorMap() {
        return TAGS;
    }

    @Override
    public AttributesDescriptor @NotNull [] getAttributeDescriptors() {
        return DESCRIPTORS;
    }

    @Override
    public ColorDescriptor @NotNull [] getColorDescriptors() {
        return ColorDescriptor.EMPTY_ARRAY;
    }

    @NotNull
    @Override
    public String getDisplayName() {
        return "Mond";
    }
}
