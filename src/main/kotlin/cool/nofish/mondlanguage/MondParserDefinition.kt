package cool.nofish.mondlanguage

import com.intellij.lang.ASTNode
import com.intellij.lang.ParserDefinition
import com.intellij.lang.PsiParser
import com.intellij.lexer.Lexer
import com.intellij.openapi.project.Project
import com.intellij.psi.FileViewProvider
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.TokenType
import com.intellij.psi.tree.IFileElementType
import com.intellij.psi.tree.TokenSet
import cool.nofish.mondlanguage.parser.MondParser
import cool.nofish.mondlanguage.psi.MondFile
import cool.nofish.mondlanguage.psi.MondTypes

class MondParserDefinition : ParserDefinition {
    companion object {
        @JvmField
        val WHITE_SPACES: TokenSet = TokenSet.create(TokenType.WHITE_SPACE)

        private val FILE = IFileElementType(MondLanguage.INSTANCE)
    }

    override fun createLexer(project: Project): Lexer = MondLexerAdapter()

    override fun createParser(project: Project): PsiParser = MondParser()

    override fun getFileNodeType(): IFileElementType = FILE

    override fun getWhitespaceTokens(): TokenSet = WHITE_SPACES

    override fun getCommentTokens(): TokenSet = MondTokenSets.COMMENTS

    override fun getStringLiteralElements(): TokenSet = MondTokenSets.STRINGS

    override fun createElement(node: ASTNode): PsiElement = MondTypes.Factory.createElement(node)

    override fun createFile(viewProvider: FileViewProvider): PsiFile = MondFile(viewProvider)

    override fun spaceExistenceTypeBetweenTokens(
        left: ASTNode,
        right: ASTNode
    ): ParserDefinition.SpaceRequirements = ParserDefinition.SpaceRequirements.MAY
}
