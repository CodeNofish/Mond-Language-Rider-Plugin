using System.IO;
using System.Linq;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 import / from-import 语句：支持整模块导入与按字段解构导入。
/// 整模块导入时以模块文件名推导绑定名，并要求其可作为合法标识符使用。
/// </summary>
internal class ImportParselet : IStatementParselet {
  /// <summary>
  /// 解析模块名及导入形式，构造导入节点；绑定名不合法时抛出编译错误。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">import 或 from 关键字 token。</param>
  /// <param name="trailingSemicolon">输出参数，置 true 表示语句以分号结束。</param>
  /// <returns>导入语句节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = true;

    var moduleName = ParseModuleName(parser, out var moduleNameToken);

    if (token.Type == TokenType.From) {
      parser.Take(TokenType.Import);
      parser.Take(TokenType.LeftBrace);

      // from-import：按对象解构语法挑选要导入的字段
      var fields = VarParselet.ParseObjectDestructuring(parser);
      return new ImportExpression(token, moduleName, fields);
    }

    // 整模块导入的绑定名取自文件名，需符合大写开头的标识符要求
    var moduleBindName = Path.GetFileNameWithoutExtension(moduleName);
    if (string.IsNullOrWhiteSpace(moduleBindName)) throw new MondCompilerException(moduleNameToken, CompilerError.ImportEmptyModuleFileName);

    if (!char.IsUpper(moduleBindName[0]) || !moduleBindName.All(c => char.IsLetterOrDigit(c) || c == '_'))
      throw new MondCompilerException(moduleNameToken, CompilerError.ImportInvalidBoundName, moduleName, moduleBindName);

    return new ImportExpression(token, moduleName, moduleBindName);
  }

  /// <summary>
  /// 读取模块名 token（标识符或字符串），并校验其非空。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="moduleNameToken">输出参数，返回原始 token，用于错误定位。</param>
  /// <returns>模块名字符串。</returns>
  public static string ParseModuleName(Parser parser, out Token moduleNameToken) {
    moduleNameToken = parser.Take();

    if (moduleNameToken.Type != TokenType.Identifier && moduleNameToken.Type != TokenType.String)
      throw new MondCompilerException(moduleNameToken, CompilerError.ImportExpectedModuleName, moduleNameToken);

    var moduleName = moduleNameToken.Contents;
    if (string.IsNullOrWhiteSpace(moduleName)) throw new MondCompilerException(moduleNameToken, CompilerError.ImportEmptyModuleName);

    return moduleName;
  }
}
