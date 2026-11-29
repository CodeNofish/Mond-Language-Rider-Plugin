using System.Linq;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 export 语句：可导出 const 变量、fun/seq 声明，或用 * from 转发整个模块。
/// 导出目标必须是带标识符的声明，便于其他模块按名称引用。
/// </summary>
internal class ExportParselet : IStatementParselet {
  /// <summary>
  /// 调用对应 parselet 解析被导出的声明，并校验其确实声明了标识符。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">export 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，由被导出的声明形式决定。</param>
  /// <returns>导出语句节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    Expression expr;
    if (parser.Match(TokenType.Const)) {
      var constToken = parser.Take();
      expr = new VarParselet(true).Parse(parser, constToken, out trailingSemicolon);
    } else if (parser.Match(TokenType.Fun) || parser.Match(TokenType.Seq)) {
      var typeToken = parser.Take();
      expr = typeToken.Type == TokenType.Fun
        ? new FunctionParselet().Parse(parser, typeToken, out trailingSemicolon)
        : new SequenceParselet().Parse(parser, typeToken, out trailingSemicolon);
    // * from module：整模块转发导出，不产生新的声明
    } else if (parser.MatchAndTake(TokenType.Multiply)) {
      parser.Take(TokenType.From);
      var moduleName = ImportParselet.ParseModuleName(parser, out _);
      trailingSemicolon = true;
      return new ExportAllExpression(token, moduleName);
    } else {
      throw new MondCompilerException(token, CompilerError.ExportMustBeFollowedByKeywords);
    }

    if (expr is not IDeclarationExpression declaration) throw new MondCompilerException(token, CompilerError.ExportMustBeFollowedByDeclaration);

    // 补齐声明的结束位置，便于错误信息定位
    expr.EndToken = parser.Previous;

    var identifiers = declaration.DeclaredIdentifiers;
    // 空声明无法按名称导出，提前报错以避免生成无效导出表
    if (identifiers == null || !identifiers.Any()) throw new MondCompilerException(token, CompilerError.ExportMustBeFollowedByNonEmptyDeclaration);

    return new ExportExpression(token, expr);
  }
}
