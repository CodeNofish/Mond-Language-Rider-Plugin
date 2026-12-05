package cool.nofish.mondlanguage

import com.intellij.openapi.editor.colors.TextAttributesKey
import com.intellij.openapi.fileTypes.SyntaxHighlighter
import com.intellij.openapi.options.colors.AttributesDescriptor
import com.intellij.openapi.options.colors.ColorDescriptor
import com.intellij.openapi.options.colors.ColorSettingsPage
import javax.swing.Icon

class MondColorSettingsPage : ColorSettingsPage {
    companion object {
        private val DESCRIPTORS = arrayOf(
            AttributesDescriptor("Keywords", MondSyntaxHighlighter.KEYWORD),
            AttributesDescriptor("Constants", MondSyntaxHighlighter.CONSTANT),
            AttributesDescriptor("Numbers", MondSyntaxHighlighter.NUMBER),
            AttributesDescriptor("Strings", MondSyntaxHighlighter.STRING),
            AttributesDescriptor("Line comments", MondSyntaxHighlighter.LINE_COMMENT),
            AttributesDescriptor("Block comments", MondSyntaxHighlighter.BLOCK_COMMENT),
            AttributesDescriptor("Operators", MondSyntaxHighlighter.OPERATOR),
            AttributesDescriptor("Braces", MondSyntaxHighlighter.BRACES),
            AttributesDescriptor("Brackets", MondSyntaxHighlighter.BRACKETS),
            AttributesDescriptor("Parentheses", MondSyntaxHighlighter.PARENTHESES),
            AttributesDescriptor("Comma", MondSyntaxHighlighter.COMMA),
            AttributesDescriptor("Semicolon", MondSyntaxHighlighter.SEMICOLON),
            AttributesDescriptor("Identifiers", MondSyntaxHighlighter.IDENTIFIER),
            AttributesDescriptor("Local variables", MondSyntaxHighlighter.LOCAL_VARIABLE),
            AttributesDescriptor("Parameters", MondSyntaxHighlighter.PARAMETER),
            AttributesDescriptor("Imported symbols", MondSyntaxHighlighter.IMPORT_BINDING),
            AttributesDescriptor("Constant declarations", MondSyntaxHighlighter.CONST_DECLARATION),
            AttributesDescriptor("Built-in functions", MondSyntaxHighlighter.BUILTIN),
            AttributesDescriptor("Decorators", MondSyntaxHighlighter.DECORATOR),
            AttributesDescriptor("Host globals", MondSyntaxHighlighter.HOST_GLOBAL)
        )

        private val TAGS: Map<String, TextAttributesKey> = mapOf(
            "local" to MondSyntaxHighlighter.LOCAL_VARIABLE,
            "param" to MondSyntaxHighlighter.PARAMETER,
            "imported" to MondSyntaxHighlighter.IMPORT_BINDING,
            "const" to MondSyntaxHighlighter.CONST_DECLARATION,
            "builtin" to MondSyntaxHighlighter.BUILTIN,
            "decorator" to MondSyntaxHighlighter.DECORATOR,
            "host" to MondSyntaxHighlighter.HOST_GLOBAL
        )
    }

    override fun getIcon(): Icon? = MondIcons.FILE

    override fun getHighlighter(): SyntaxHighlighter = MondSyntaxHighlighter()

    override fun getDemoText(): String =
        "// Mond language demo\n" +
            "import <imported>Utilities</imported>;\n" +
            "const <const>limit</const> = 10;\n" +
            "var <local>numbers</local> = [1, 2, 3,];\n" +
            "var <local>config</local> = { name: \"mond\", version: 1 };\n" +
            "@<decorator>decorate</decorator>\n" +
            "fun sum(<param>a</param>, <param>b</param>) -> <param>a</param> + <param>b</param>;\n" +
            "<host>console</host>.<builtin>printLn</builtin>(<local>limit</local>);\n" +
            "foreach (var <local>item</local> in <local>numbers</local>) {\n" +
            "    <builtin>print</builtin>(<local>item</local>);\n" +
            "}\n"

    override fun getAdditionalHighlightingTagToDescriptorMap(): Map<String, TextAttributesKey>? = TAGS

    override fun getAttributeDescriptors(): Array<AttributesDescriptor> = DESCRIPTORS

    override fun getColorDescriptors(): Array<ColorDescriptor> = ColorDescriptor.EMPTY_ARRAY

    override fun getDisplayName(): String = "Mond"
}
