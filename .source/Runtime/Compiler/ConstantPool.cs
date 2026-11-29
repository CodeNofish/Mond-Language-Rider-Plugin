using System.Collections.Generic;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// 编译器常量池：按值去重数字/字符串等常量，并为其分配稳定的索引。
/// 生成的 MondProgram 保存索引表和值列表，VM 通过 ConstantOperand.Id 反查常量。
/// </summary>
internal class ConstantPool<T> {
  private Dictionary<T, ConstantOperand<T>> _operands;
  private int _nextId;

  public ConstantPool() {
    _operands = new Dictionary<T, ConstantOperand<T>>();
    _nextId = 0;
  }

  /// <summary>
  /// 按 Id 顺序重建常量列表；每次读取都会分配新列表，编译流程中应只在生成 MondProgram 时取一次。
  /// </summary>
  public List<T> Items {
    get {
      var items = new List<T>(_nextId);

      for (var i = 0; i < _nextId; i++) items.Add(default);

      foreach (var operand in _operands.Values) items[operand.Id] = operand.Value;

      return items;
    }
  }

  /// <summary>
  /// 取得常量对应的操作数；相同值复用同一个 Id，避免脚本里重复字面量造成冗余常量和额外 GC 压力。
  /// </summary>
  public ConstantOperand<T> GetOperand(T value) {
    if (_operands.TryGetValue(value, out var operand))
      return operand;

    operand = new ConstantOperand<T>(_nextId++, value);
    _operands.Add(value, operand);
    return operand;
  }
}
