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
            new AttributesDescriptor("Identifiers", MondSyntaxHighlighter.IDENTIFIER)
    };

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
                + "const limit = 10;\n"
                + "var numbers = [1, 2, 3,];\n"
                + "var config = { name: \"mond\", version: 1 };\n"
                + "@decorate\n"
                + "fun sum(a, b) -> a + b;\n"
                + "seq counter(n) {\n"
                + "    for (var i = 0; i < n; i++) {\n"
                + "        yield i;\n"
                + "    }\n"
                + "}\n"
                + "if (limit > 0 && numbers[0] != null) {\n"
                + "    print(sum(1, 2));\n"
                + "} else {\n"
                + "    print(\"empty\");\n"
                + "}\n";
    }

    @Nullable
    @Override
    public Map<String, TextAttributesKey> getAdditionalHighlightingTagToDescriptorMap() {
        return null;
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
