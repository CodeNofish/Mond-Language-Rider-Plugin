using System;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// 按 int 槽位写入 Mond 字节码的只进缓冲区，并把指令类型打包到每条指令首个 int 的高 8 位。
/// 由 ExpressionCompiler 在标签全部绑定后创建，写满后通过 GetBuffer 一次性取出数组。
/// </summary>
internal class BytecodeWriter {
  private readonly int[] _bytecode;

  /// <summary>
  /// 当前已写入的 int 槽位数，用于校验指令长度计算结果与实际写入量是否一致。
  /// </summary>
  public int Offset { get; private set; }

  /// <summary>
  /// 创建固定长度的写入器；长度来自所有指令 Length 的总和，写入期间不会扩容。
  /// </summary>
  public BytecodeWriter(int length) {
    if (length < 0) throw new ArgumentOutOfRangeException(nameof(length));

    _bytecode = new int[length];
    Offset = 0;
  }

  /// <summary>
  /// 返回完整字节码数组；只有在缓冲区被恰好写满时才能调用，否则说明指令长度或标签绑定存在问题。
  /// </summary>
  public int[] GetBuffer() {
    if (Offset != _bytecode.Length) throw new InvalidOperationException("Not finished writing bytecode yet.");

    return _bytecode;
  }

  /// <summary>
  /// 写入一个已编码的 int 槽位，超出预计算长度时立即报错，避免生成被截断的字节码。
  /// </summary>
  public void Write(int value) {
    if (Offset >= _bytecode.Length) throw new InvalidOperationException("Attempted to write too much bytecode data.");

    _bytecode[Offset++] = value;
  }

  /// <summary>
  /// 写入可选操作数；为空时不占用槽位，用于“无额外操作数”指令的紧凑编码。
  /// </summary>
  public void Write(int? value) {
    if (value.HasValue) Write(value.Value);
  }

  /// <summary>
  /// 将指令类型和首个操作数合并写入一个 int。
  /// </summary>
  /// <param name="instructionType">编码在高 8 位的指令类型。</param>
  /// <param name="value">编码在低 24 位的操作数。</param>
  public void Write(InstructionType instructionType, int value) {
    if (value > 0x00FFFFFF || value < unchecked((int)0xFF000000)) throw new ArgumentException("Operand would be overwritten by instruction type.", nameof(value));

    // VM 取指时一次解码：高 8 位是指令类型，低 24 位是操作数索引或立即数
    var constructedValue = ((int)instructionType << 24) | (value & 0x00FFFFFF);
    Write(constructedValue);
  }
}
