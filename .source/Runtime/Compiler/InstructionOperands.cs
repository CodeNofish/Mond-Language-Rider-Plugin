using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// 指令操作数的统一编码协议：FirstValue 与指令类型合并进同一个 int，
/// Length 表示该操作数额外占用的 int 槽位数，Write 负责输出后续数据。
/// </summary>
internal interface IInstructionOperand {
  void Print();

  /// <summary>
  /// Size in ints (so length 1 is 4 bytes)
  /// </summary>
  int Length { get; }

  /// <summary>
  /// Value to encode with the instruction type (24 bits max)
  /// </summary>
  int? FirstValue { get; }

  /// <summary>
  /// Writes additional data (not including FirstValue!)
  /// </summary>
  void Write(BytecodeWriter writer);
}

/// <summary>
/// 延迟构造的操作数：在标签或槽位数量确定后才调用工厂，避免编译早期拿到错误的值。
/// 结果只计算一次并缓存，Print/Length/Write 均代理给实际操作数。
/// </summary>
internal class DeferredOperand<T> : IInstructionOperand where T : IInstructionOperand {
  private readonly Func<T> _valueFactory;
  private bool _hasValue;
  private T _value;

  /// <summary>
  /// 首次访问时调用工厂求值并缓存；编译期间对同一操作数的多次访问保证得到同一实例。
  /// </summary>
  public T Value {
    get {
      if (!_hasValue) {
        _value = _valueFactory();
        _hasValue = true;
      }

      return _value;
    }
  }

  public DeferredOperand(Func<T> valueFactory) {
    _valueFactory = valueFactory ?? throw new ArgumentNullException(nameof(valueFactory));
    _hasValue = false;
    _value = default;
  }

  public void Print() {
    Value.Print();
  }

  public int Length => Value.Length;

  public int? FirstValue => Value.FirstValue;

  public void Write(BytecodeWriter writer) {
    Value.Write(writer);
  }
}

/// <summary>
/// 把一组操作数打包进单条指令：首个子操作数的 FirstValue 与指令类型合并，
/// 其余子操作数依次占用后续槽位，常用于跳转表和调用实参列表。
/// </summary>
internal class ListOperand<T> : IInstructionOperand where T : IInstructionOperand {
  public ReadOnlyCollection<T> Operands { get; }

  public ListOperand(List<T> operands) {
    Operands = operands.AsReadOnly();
  }

  public void Print() {
    foreach (var operand in Operands) operand.Print();
  }

  public int Length => Operands.Sum(o => o.Length);

  public int? FirstValue =>
    Operands.Count > 0
      ? Operands[0].FirstValue
      : null;

  public void Write(BytecodeWriter writer) {
    if (Operands.Count == 0) return;

    Operands[0].Write(writer);

    foreach (var operand in Operands.Skip(1)) {
      writer.Write(operand.FirstValue);
      operand.Write(writer);
    }
  }
}

/// <summary>
/// 直接编码在指令首值中的整数操作数，占一个 int 槽位，无需额外写入数据。
/// 常用于局部变量索引、参数个数和行列号。
/// </summary>
internal class ImmediateOperand : IInstructionOperand {
  public int Value { get; }

  public ImmediateOperand(int value) {
    Value = value;
  }

  public void Print() {
    Console.Write("{0,-30} (immediate)", Value);
  }

  public int Length => 1;

  public int? FirstValue => Value;

  public void Write(BytecodeWriter writer) { }
}

/// <summary>
/// 常量池引用的操作数：Id 写入字节码，真正的常量值保存在 MondProgram 的常量表中。
/// </summary>
internal class ConstantOperand<T> : IInstructionOperand {
  public int Id { get; }
  public T Value { get; }

  public ConstantOperand(int id, T value) {
    Id = id;
    Value = value;
  }

  public void Print() {
    Console.Write("{0,-30} (const {1})", Value, Id);
  }

  public int Length => 1;

  public int? FirstValue => Id;

  public void Write(BytecodeWriter writer) { }
}

/// <summary>
/// 标识符寻址信息：记录所属作用域、栈帧深度和槽位 Id，并携带只读/全局/捕获标志。
/// 首值编码帧深度，附加 int 编码 Id，VM 据此选择全局、局部、参数或捕获数组读写。
/// </summary>
internal class IdentifierOperand : IInstructionOperand {
  public Scope Scope { get; }
  public int FrameIndex { get; }
  public int Id { get; set; }
  public string Name { get; }
  public bool IsReadOnly { get; }
  public bool IsGlobal { get; }
  public bool IsCaptured { get; set; }
  public IdentifierOperand CaptureArray { get; set; }

  public IdentifierOperand(Scope scope, int frameIndex, string name, bool isReadOnly, bool isGlobal) {
    Scope = scope;
    FrameIndex = frameIndex;
    Name = name;
    IsReadOnly = isReadOnly;
    IsGlobal = isGlobal;
  }

  public virtual void Print() {
    if (IsGlobal) Console.WriteLine("{0,-30} (global)", Name);
    if (IsCaptured)
      Console.Write("{0,-30} (frame {1} capture {2} array {3})", Name, FrameIndex, Id, CaptureArray.Id);
    else
      Console.Write("{0,-30} (frame {1} ident {2})", Name, FrameIndex, Id);
  }

  public int Length => 2;

  public int? FirstValue => FrameIndex;

  public void Write(BytecodeWriter writer) {
    writer.Write(Id);
  }
}

/// <summary>
/// 函数参数专用的标识符操作数：Id 与形参下标一致，便于使用 LdArgF/StArgF 快速寻址。
/// </summary>
internal class ArgumentIdentifierOperand : IdentifierOperand {
  public int ArgumentId { get; }

  public ArgumentIdentifierOperand(Scope scope, int frameIndex, int index, string name)
    : base(scope, frameIndex, name, false, false) {
    ArgumentId = index;
  }

  public override void Print() {
    Console.Write("{0,-30} (frame {1} arg {2})", Name, FrameIndex, Id);
  }
}

/// <summary>
/// 跳转标签：编译期通过 Id 唯一标识，补丁阶段把 Position 绑定到目标指令偏移。
/// 首值就是该偏移，未绑定时读取会抛异常以暴露遗漏的标签。
/// </summary>
internal class LabelOperand : IInstructionOperand {
  public int Id { get; }
  public string Name { get; }
  public int? Position;

  public LabelOperand(int id, string name = null) {
    Id = id;
    Name = name;
    Position = null;
  }

  public void Print() {
    var name = $"lbl_{Id}{(Name != null ? "_" : "")}{Name}";
    Console.Write("{0,-30} (label)", name);
  }

  public int Length => 1;

  /// <summary>
  /// 返回绑定后的目标偏移；未绑定说明有跳转标签遗漏补丁，属于编译期错误。
  /// </summary>
  public int? FirstValue {
    get {
      if (!Position.HasValue)
        throw new Exception($"Label '{Name}' not bound");

      return Position.Value;
    }
  }

  public void Write(BytecodeWriter writer) { }
}

/// <summary>
/// 调试专用的标识符描述：汇总名称、读写属性、捕获状态和槽位编号。
/// 只参与 MondDebugInfo 构建，不参与字节码编码，因此 Length 为 0 且禁止 Write。
/// </summary>
internal class DebugIdentifierOperand : IInstructionOperand {
  public ConstantOperand<string> Name { get; }
  public bool IsReadOnly { get; }
  public bool IsGlobal { get; }
  public bool IsCaptured { get; }
  public bool IsArgument { get; }
  public int FrameIndex { get; }
  public int Id { get; }

  public DebugIdentifierOperand(ConstantOperand<string> name, bool isReadOnly, bool isGlobal, bool isCaptured, bool isArgument, int frameIndex, int id) {
    Name = name;
    IsReadOnly = isReadOnly;
    IsGlobal = isGlobal;
    IsCaptured = isCaptured;
    IsArgument = isArgument;
    FrameIndex = frameIndex;
    Id = id;
  }

  public virtual void Print() {
    var flags = "r";
    if (!IsReadOnly) flags += "w";
    if (IsCaptured) flags += "c";
    if (IsArgument) flags = "a" + flags;
    if (IsGlobal) flags = "g" + flags;
    var desc = $"{FrameIndex}:{Id}={Name.Value}[{flags}]";
    Console.Write("{0,-30} (dbgident)", desc);
  }

  public int Length => 0;

  public int? FirstValue => throw new NotSupportedException();

  public void Write(BytecodeWriter writer) {
    throw new NotSupportedException();
  }
}
