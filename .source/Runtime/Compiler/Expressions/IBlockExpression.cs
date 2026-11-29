namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 标记接口：标识语句块类表达式。父表达式据此判断子节点的求值结果会被块丢弃，
/// 从而安全地使用就地自增、就地复合赋值等省去回读的优化。
/// </summary>
internal interface IBlockExpression { }
