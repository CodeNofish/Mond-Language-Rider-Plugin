using System;
using System.Collections.Generic;
using System.Linq;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// 编译期词法作用域：维护标识符到槽位操作数的映射，以及帧深度和词法深度。
/// 预处理阶段为局部变量、参数和捕获变量分配编号，并按需创建捕获数组的内部变量。
/// </summary>
internal class Scope {
  private readonly Dictionary<string, IdentifierOperand> _identifiers;
  private bool _finishedPreprocess;
  private int _nextId;

  public int Id { get; }
  public int FrameDepth { get; }
  public int LexicalDepth { get; }
  public Scope Previous { get; }
  /// <summary>
  /// 退出作用域时触发的回调，用于绑定调试 Scope 伪指令的结束标签。
  /// </summary>
  public Action PopAction { get; set; }

  /// <summary>
  /// 保存本作用域捕获变量的数组，未发生捕获时为 null。
  /// </summary>
  public IdentifierOperand CaptureArray { get; private set; }

  /// <summary>
  /// 当前帧已分配的局部变量槽位数，Enter 指令据此预留栈空间。
  /// </summary>
  public int IdentifierCount => _nextId;

  public IEnumerable<IdentifierOperand> Identifiers => _identifiers.Values;

  public Scope(int id, int frameDepth, int lexicalDepth, Scope previous, Action popAction = null) {
    _identifiers = new Dictionary<string, IdentifierOperand>();
    _nextId = 0;

    Id = id;
    FrameDepth = frameDepth;
    LexicalDepth = lexicalDepth;
    Previous = previous;
    PopAction = popAction;
  }

  /// <summary>
  /// 定义普通局部变量；预处理完成后禁止新增，避免槽位编号失效。同名已存在时返回 false。
  /// </summary>
  public bool Define(string name, bool isReadOnly) {
    if (_finishedPreprocess)
      throw new InvalidOperationException();

    if (IsDefined(name))
      return false;

    var identifier = new IdentifierOperand(this, FrameDepth, name, isReadOnly, false);
    _identifiers.Add(name, identifier);
    return true;
  }

  /// <summary>
  /// 定义只读全局变量，赋值时会走全局字段写入路径；重复定义返回 false。
  /// </summary>
  public bool DefineGlobal(string name) {
    if (_finishedPreprocess)
      throw new InvalidOperationException();

    if (IsDefined(name))
      return false;

    var identifier = new IdentifierOperand(this, FrameDepth, name, true, true);
    _identifiers.Add(name, identifier);
    return true;
  }

  /// <summary>
  /// 定义形参并把槽位 Id 设为形参下标；以 # 开头的内部参数允许重名。
  /// </summary>
  public bool DefineArgument(int index, string name) {
    if (_finishedPreprocess)
      throw new InvalidOperationException();

    if (name[0] != '#' && IsDefined(name))
      return false;

    var identifier = new ArgumentIdentifierOperand(this, FrameDepth, index, name);
    identifier.Id = index;
    _identifiers.Add(name, identifier);
    return true;
  }

  /// <summary>
  /// 定义以 # 开头的编译器内部变量，可自动生成 #name_0 形式的不冲突名字。
  /// 预处理之后仍允许新增，但这类变量不会被闭包捕获。
  /// </summary>
  public IdentifierOperand DefineInternal(string name, bool canHaveMultiple = false) {
    name = "#" + name;

    var frameScope = GetFrameScope();

    IdentifierOperand identifier;
    if (canHaveMultiple) {
      var n = 0;
      string numberedName;

      while (true) {
        numberedName = $"{name}_{n++}";

        if (!IsDefined(numberedName))
          break;
      }

      identifier = new IdentifierOperand(this, FrameDepth, numberedName, false, false);
    } else {
      if (IsDefined(name)) throw new InvalidOperationException($"Cannot define multiple internal variables named `{name}`");

      identifier = new IdentifierOperand(this, FrameDepth, name, false, false);
    }

    _identifiers.Add(identifier.Name, identifier);

    // 预处理后新增的内部变量只能追加槽位，绝不参与捕获
    // we only support adding new internal variables after the first pass. these are never allowed to be captured!
    if (_finishedPreprocess) identifier.Id = frameScope._nextId++;

    return identifier;
  }

  /// <summary>
  /// 从当前作用域解析标识符；inherit 为真时沿 Previous 链向外层查找。
  /// </summary>
  public IdentifierOperand Get(string name, bool inherit = true) {
    if (_identifiers.TryGetValue(name, out var identifier))
      return identifier;

    if (inherit && Previous != null)
      return Previous.Get(name);

    return null;
  }

  public bool IsDefined(string name, bool inherit = true) {
    return Get(name, inherit) != null;
  }

  /// <summary>
  /// 为作用域内标识符分配最终槽位：捕获变量单独编号并指向捕获数组，
  /// 普通局部变量按帧连续编号；该方法只允许调用一次。
  /// </summary>
  /// <returns>捕获数组变量及其元素个数，供 PushScope 初始化指令使用。</returns>
  public (IdentifierOperand CaptureArray, int CaptureCount) Preprocess() {
    if (_finishedPreprocess) throw new InvalidOperationException();

    var frameScope = GetFrameScope();
    var hasCapturedVars = _identifiers.Values.Any(i => i.IsCaptured);
    var captureArray = hasCapturedVars
      ? DefineInternal($"frame_{Id}")
      : null;
    var nextCaptureId = 0;

    foreach (var identifier in _identifiers.Values)
      if (identifier.IsCaptured) {
        identifier.Id = nextCaptureId++;
        identifier.CaptureArray = captureArray;
      } else if (identifier is not ArgumentIdentifierOperand) {
        identifier.Id = frameScope._nextId++;
      }

    _finishedPreprocess = true;
    CaptureArray = captureArray;
    return (captureArray, nextCaptureId);
  }

  /// <summary>
  /// 向上查找与本作用域同属一个栈帧的最外层作用域，作为局部变量编号的分配者。
  /// </summary>
  private Scope GetFrameScope() {
    Scope frameScope = null;

    if (Previous != null) {
      var curr = Previous;
      while (curr.FrameDepth == FrameDepth) {
        frameScope = curr;

        if (curr.Previous == null)
          break;

        curr = curr.Previous;
      }
    }

    return frameScope ?? this;
  }
}
