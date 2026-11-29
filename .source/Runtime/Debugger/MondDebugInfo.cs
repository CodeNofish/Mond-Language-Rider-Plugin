using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Fishwork.Mond.Debugger;

/// <summary>
/// 编译时生成的调试信息容器：保存源码文本、函数与语句的地址映射、位置表以及作用域/标识符表。
/// 调试器和求值器通过地址反查源码位置，通过作用域链确定断点处可见的变量。
/// 查找方法按地址做二分，FindScope 的结果按深度缓存，适合断点暂停时的低频查询。
/// </summary>
public class MondDebugInfo {
  /// <summary>
  /// 函数入口信息：字节码地址与函数名在字符串表中的索引。
  /// </summary>
  public readonly struct Function {
    /// <summary>
    /// 函数入口的字节码地址。
    /// </summary>
    public int Address { get; }

    /// <summary>
    /// 函数名在程序字符串表中的索引。
    /// </summary>
    public int Name { get; }

    public Function(int address, int name) {
      Address = address;
      Name = name;
    }
  }

  /// <summary>
  /// 单条字节码指令对应的源码位置（行、列）。
  /// </summary>
  public readonly struct Position {
    /// <summary>
    /// 指令的字节码地址。
    /// </summary>
    public int Address { get; }

    /// <summary>
    /// 源码行号。
    /// </summary>
    public int LineNumber { get; }

    /// <summary>
    /// 源码列号。
    /// </summary>
    public int ColumnNumber { get; }

    public Position(int address, int lineNumber, int columnNumber) {
      Address = address;
      LineNumber = lineNumber;
      ColumnNumber = columnNumber;
    }
  }

  /// <summary>
  /// 语句与其字节码首地址以及源码行列范围的映射，断点和单步执行都以此为单位。
  /// </summary>
  public readonly struct Statement {
    /// <summary>
    /// 语句对应的检查点字节码地址。
    /// </summary>
    public int Address { get; }

    /// <summary>
    /// 语句起始行号。
    /// </summary>
    public int StartLineNumber { get; }

    /// <summary>
    /// 语句起始列号。
    /// </summary>
    public int StartColumnNumber { get; }

    /// <summary>
    /// 语句结束行号。
    /// </summary>
    public int EndLineNumber { get; }

    /// <summary>
    /// 语句结束列号。
    /// </summary>
    public int EndColumnNumber { get; }

    public Statement(int address, int startLine, int startColumn, int endLine, int endColumn) {
      Address = address;
      StartLineNumber = startLine;
      StartColumnNumber = startColumn;
      EndLineNumber = endLine;
      EndColumnNumber = endColumn;
    }
  }

  /// <summary>
  /// 词法作用域信息：地址区间、嵌套深度、父作用域以及其中声明的标识符集合。
  /// 通过 ParentId 串成链，调试器可在断点处沿链向上收集可见变量。
  /// </summary>
  public class Scope {
    /// <summary>
    /// 作用域编号，同时也是 _scopes 列表中的下标。
    /// </summary>
    public int Id { get; }

    /// <summary>
    /// 该作用域变量所在的调用帧下标。
    /// </summary>
    public int FrameIndex { get; }

    /// <summary>
    /// 嵌套深度，越大表示越靠内。
    /// </summary>
    public int Depth { get; }

    /// <summary>
    /// 父作用域编号，最外层为负数。
    /// </summary>
    public int ParentId { get; }

    /// <summary>
    /// 作用域生效的起始字节码地址（含）。
    /// </summary>
    public int StartAddress { get; }

    /// <summary>
    /// 作用域生效的结束字节码地址（含）。
    /// </summary>
    public int EndAddress { get; }

    /// <summary>
    /// 该作用域中声明的标识符列表，只读视图。
    /// </summary>
    public ReadOnlyCollection<Identifier> Identifiers;

    /// <summary>
    /// 创建作用域信息，并把标识符列表转为只读视图以避免外部修改。
    /// </summary>
    public Scope(int id, int frameIndex, int depth, int parentId, int startAddress, int endAddress, List<Identifier> identifiers) {
      Id = id;
      FrameIndex = frameIndex;
      Depth = depth;
      ParentId = parentId;
      StartAddress = startAddress;
      EndAddress = endAddress;
      Identifiers = identifiers?.AsReadOnly();
    }
  }

  /// <summary>
  /// 标识符的存储与访问特性标志，可在断点求值时决定去全局表、闭包还是局部变量槽读取。
  /// </summary>
  [Flags]
  public enum IdentifierFlags : byte {
    /// <summary>
    /// 只读标识符，不允许在调试器中赋值。
    /// </summary>
    IsReadOnly = 1 << 0,

    /// <summary>
    /// 全局标识符，不占用调用帧槽位。
    /// </summary>
    IsGlobal = 1 << 1,

    /// <summary>
    /// 被闭包捕获的标识符，保存在 upvalue 中。
    /// </summary>
    IsCaptured = 1 << 2,

    /// <summary>
    /// 函数参数，通过 ReturnAddress 按索引访问。
    /// </summary>
    IsArgument = 1 << 3
  }

  /// <summary>
  /// 作用域中的一个标识符：名称在字符串表中的索引、存储标志与槽位编号。
  /// </summary>
  public readonly struct Identifier {
    /// <summary>
    /// 变量名在程序字符串表中的索引。
    /// </summary>
    public int Name { get; }

    /// <summary>
    /// 决定变量存储位置的标志组合。
    /// </summary>
    public IdentifierFlags Flags { get; }

    /// <summary>
    /// 是否为只读变量。
    /// </summary>
    public bool IsReadOnly => Flags.HasFlag(IdentifierFlags.IsReadOnly);

    /// <summary>
    /// 是否为全局变量。
    /// </summary>
    public bool IsGlobal => Flags.HasFlag(IdentifierFlags.IsGlobal);

    /// <summary>
    /// 是否为闭包捕获变量。
    /// </summary>
    public bool IsCaptured => Flags.HasFlag(IdentifierFlags.IsCaptured);

    /// <summary>
    /// 是否为函数参数。
    /// </summary>
    public bool IsArgument => Flags.HasFlag(IdentifierFlags.IsArgument);

    /// <summary>
    /// 变量在对应存储区中的槽位编号。
    /// </summary>
    public int Id { get; }

    /// <summary>
    /// 直接用标志组合创建标识符信息。
    /// </summary>
    public Identifier(int name, IdentifierFlags flags, int id) {
      Name = name;
      Flags = flags;
      Id = id;
    }

    /// <summary>
    /// 由一组布尔特性构造标识符信息，便于编译器侧按语义填写。
    /// </summary>
    public Identifier(int name, bool isReadOnly, bool isGlobal, bool isCaptured, bool isArgument, int id)
      : this(name, GetFlags(isReadOnly, isGlobal, isCaptured, isArgument), id) { }

    /// <summary>
    /// 把布尔特性打包为位标志。
    /// </summary>
    private static IdentifierFlags GetFlags(bool isReadOnly, bool isGlobal, bool isCaptured, bool isArgument) {
      IdentifierFlags result = 0;
      if (isReadOnly) result |= IdentifierFlags.IsReadOnly;
      if (isGlobal) result |= IdentifierFlags.IsGlobal;
      if (isCaptured) result |= IdentifierFlags.IsCaptured;
      if (isArgument) result |= IdentifierFlags.IsArgument;
      return result;
    }
  }

  // 以下列表按地址排序，供二分查找使用；为空表示该类调试信息不可用
  private readonly List<Function> _functions;
  private readonly List<Position> _lines;
  private readonly List<Statement> _statements;
  private readonly List<Scope> _scopes;

  // 按深度分桶并按起始地址排序的作用域缓存，首次 FindScope 时惰性构建
  private List<List<Scope>> _unpackedScopes;

  /// <summary>
  /// 源文件名；编译时未提供则为空引用。
  /// </summary>
  public string FileName { get; }

  /// <summary>
  /// 完整的脚本文本；编译时未提供则为空引用，某些客户端展示需要它。
  /// </summary>
  public string SourceCode { get; }

  /// <summary>
  /// 函数入口表，按地址升序排列。
  /// </summary>
  public ReadOnlyCollection<Function> Functions => _functions?.AsReadOnly();

  /// <summary>
  /// 指令位置表，按地址升序排列。
  /// </summary>
  public ReadOnlyCollection<Position> Lines => _lines?.AsReadOnly();

  /// <summary>
  /// 语句范围表，按语句首地址升序排列。
  /// </summary>
  public ReadOnlyCollection<Statement> Statements => _statements?.AsReadOnly();

  /// <summary>
  /// 词法作用域表，按下标（Id）排列。
  /// </summary>
  public ReadOnlyCollection<Scope> Scopes => _scopes?.AsReadOnly();

  /// <summary>
  /// 由编译器填充的调试数据创建信息对象，空字符串会被规范化为 null。
  /// </summary>
  internal MondDebugInfo(string fileName, string sourceCode, List<Function> functions, List<Position> lines, List<Statement> statements, List<Scope> scopes) {
    FileName = fileName != "" ? fileName : null;
    SourceCode = sourceCode != "" ? sourceCode : null;

    _functions = functions;
    _lines = lines;
    _statements = statements;
    _scopes = scopes;
  }

  /// <summary>
  /// 查找包含给定地址的函数入口；使用二分查找定位地址最大的前一个入口。
  /// </summary>
  /// <returns>找到的函数信息，没有函数表时返回 null。</returns>
  public Function? FindFunction(int address) {
    if (_functions == null)
      return null;

    var idx = Search(_functions, new Function(address, 0), FunctionAddressComparer);
    Function? result = null;

    if (idx >= 0 && idx < _functions.Count)
      result = _functions[idx];

    return result;
  }

  /// <summary>
  /// 查找地址对应的最近源码位置，用于语句信息缺失时的兜底展示。
  /// </summary>
  /// <returns>对应的行列信息，没有位置表时返回 null。</returns>
  public Position? FindPosition(int address) {
    if (_lines == null)
      return null;

    var idx = Search(_lines, new Position(address, 0, 0), PositionAddressComparer);
    Position? result = null;

    if (idx >= 0 && idx < _lines.Count)
      result = _lines[idx];

    return result;
  }

  /// <summary>
  /// 查找地址所属的语句范围，断点对齐和单步执行都依赖它。
  /// </summary>
  /// <returns>地址所在的语句信息，没有语句表时返回 null。</returns>
  public Statement? FindStatement(int address) {
    if (_statements == null)
      return null;

    var search = new Statement(address, 0, 0, 0, 0);
    var idx = Search(_statements, search, StatementAddressComparer);
    Statement? result = null;

    if (idx >= 0 && idx < _statements.Count)
      result = _statements[idx];

    return result;
  }

  /// <summary>
  /// 找出与给定源码范围相交的语句，供客户端查询可设置断点的位置。
  /// 语句表不保证按行排序，因此这里使用线性过滤；数据量较大时有性能开销。
  /// </summary>
  /// <returns>与范围相交的语句序列。</returns>
  public IEnumerable<Statement> FindStatements(int startLine, int startColumn, int endLine, int endColumn) {
    if (_statements == null)
      return Enumerable.Empty<Statement>();

    // TODO: can we optimize? statement list isn't guaranteed to be sorted by line...
    return _statements
      .Where(s => (s.StartLineNumber == startLine && s.StartColumnNumber >= startColumn) ||
                  (s.EndLineNumber == endLine && s.EndColumnNumber <= endColumn) ||
                  (s.StartLineNumber > startLine && s.EndLineNumber < endLine));
  }

  /// <summary>
  /// 查找包含给定地址的最内层作用域；首次调用会按深度分桶并排序，之后复用缓存。
  /// </summary>
  /// <returns>最内层匹配的作用域，未找到时返回 null。</returns>
  public Scope FindScope(int address) {
    if (_scopes == null)
      return null;

    if (_unpackedScopes == null) {
      _unpackedScopes = new List<List<Scope>>(16);

      for (var i = 0; i < _scopes.Count; i++) {
        var scope = _scopes[i];

        if (scope.Id != i)
          throw new Exception();

        while (scope.Depth >= _unpackedScopes.Count) _unpackedScopes.Add(new List<Scope>(16));

        _unpackedScopes[scope.Depth].Add(scope);
      }

      foreach (var d in _unpackedScopes) d.Sort(ScopeAddressSortComparer);
    }

    // TODO: this can be faster
    for (var i = _unpackedScopes.Count - 1; i >= 0; i--) {
      var scopes = _unpackedScopes[i];

      for (var j = 0; j < scopes.Count; j++)
        if (address >= scopes[j].StartAddress && address <= scopes[j].EndAddress)
          return scopes[j];
    }

    return null;
  }

  /// <summary>
  /// 二分查找地址所在的区间起点：精确命中则直接返回，否则退回到前一个元素。
  /// </summary>
  /// <returns>候选下标，列表为空时为 -1。</returns>
  private static int Search<T>(List<T> list, T key, IComparer<T> comparer) {
    var idx = list.BinarySearch(key, comparer);

    if (idx < 0)
      idx = ~idx - 1;

    return idx;
  }

  // 统一按地址比较，保证二分查找与各查找方法使用的是同一排序规则
  private static readonly GenericComparer<Function> FunctionAddressComparer = new((x, y) => x.Address - y.Address);

  private static readonly GenericComparer<Position> PositionAddressComparer = new((x, y) => x.Address - y.Address);

  private static readonly GenericComparer<Statement> StatementAddressComparer = new((x, y) => x.Address - y.Address);

  private static readonly GenericComparer<Scope> ScopeAddressSortComparer = new((x, y) => x.StartAddress - y.StartAddress);
}
