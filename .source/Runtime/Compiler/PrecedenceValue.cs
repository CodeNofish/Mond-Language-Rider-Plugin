namespace Fishwork.Mond.Compiler;

/// <summary>
/// Pratt 解析使用的运算符优先级表：数值越大结合越紧，注册中缀 parselet 时转成 int。
/// 从赋值、三元、逻辑运算到前缀/后缀依次递增，Invalid 表示不可参与优先级比较。
/// </summary>
internal enum PrecedenceValue {
  Invalid = 0,
  Assign = 1,
  Ternary,
  ConditionalOr,
  ConditionalAnd,
  Equality,
  Relational,
  BitOr,
  BitXor,
  BitAnd,
  BitShift,
  Addition,
  Multiplication,
  Prefix,
  Postfix
}
