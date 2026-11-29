using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析全局声明语句（如 global a, b;）：收集逗号分隔的标识符，
/// 生成声明节点供编译器在运行环境中预留全局变量槽位。
/// </summary>
internal class DeclareGlobalsParselet : IStatementParselet {
  /// <summary>
  /// 读取标识符列表并构造全局变量声明节点。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">声明起始 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 true 表示语句以分号结束。</param>
  /// <returns>全局变量声明节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = true;

    var names = new List<string>();
    // 逗号后允许继续声明，直到遇到分号
    do {
      var identifier = parser.Take(TokenType.Identifier);
      names.Add(identifier.Contents);
    } while (parser.MatchAndTake(TokenType.Comma));

    return new DeclareGlobalsExpression(token, names);
  }
}
