using System;
using System.Runtime.CompilerServices;
using Fishwork.Mond.VirtualMachine;
using Closure = Fishwork.Mond.VirtualMachine.Closure;

namespace Fishwork.Mond;

/// <summary>
/// MondValue 的运算符分部：实现与 C# 类型间的隐式转换、算术、位运算和比较运算。
/// 每个运算符对数值走内联快路径，其余情况转入慢路径尝试脚本元方法，尽量避免装箱与虚调用。
/// </summary>
public partial struct MondValue {
  /// <summary>
  /// 把宿主布尔值转换为脚本的真/假常量。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static implicit operator MondValue(bool value) {
    return value ? True : False;
  }

  /// <summary>
  /// 把宿主数值转换为脚本数值。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static implicit operator MondValue(double value) {
    return new MondValue(value);
  }

  /// <summary>
  /// 把宿主字符串转换为脚本字符串；null 转换为脚本的 null。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static implicit operator MondValue(string value) {
    if (ReferenceEquals(value, null))
      return Null;

    return new MondValue(value);
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static implicit operator MondValue(MondFunction function) {
    if (ReferenceEquals(function, null))
      return Null;

    return new MondValue(new Closure(function));
  }

  /// <summary>
  /// 按脚本真值规则把值转换为 bool：真假常量直接返回，其余类型走慢路径与 __bool 元方法。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static implicit operator bool(in MondValue value) {
    if (value.Type == MondValueType.True)
      return true;

    if (value.Type == MondValueType.False)
      return false;

    return ConvertBoolSlow(value);
  }

  /// <summary>
  /// 处理非布尔常量的真值转换：undefined/null 为假，NaN 为假，其他值默认真，对象可自定义 __bool。
  /// </summary>
  private static bool ConvertBoolSlow(in MondValue value) {
    switch (value.Type) {
    case MondValueType.Undefined:
    case MondValueType.Null:
    case MondValueType.False:
      return false;

    case MondValueType.Number:
      return !double.IsNaN(value._numberValue);

    case MondValueType.Object:
      if (value.TryDispatch(Metamethod.Bool, out var result, value)) {
        if (result.Type != MondValueType.True && result.Type != MondValueType.False) {
          ThrowBoolCastWrongType();
          return false; // impossible
        }

        return result.Type == MondValueType.True;
      }

      return true;

    default:
      return true;
    }


    [MethodImpl(MethodImplOptions.NoInlining)]
    static void ThrowBoolCastWrongType() {
      throw new MondRuntimeException(RuntimeError.BoolCastWrongType);
    }
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool operator true(in MondValue value) {
    return value;
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool operator false(in MondValue value) {
    return !value;
  }

  /// <summary>
  /// 按脚本数值转换规则把值转为 double：数值直接返回，对象可通过 __number 定制，其余类型抛异常。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static implicit operator double(in MondValue value) {
    if (value.Type == MondValueType.Number)
      return value._numberValue;

    return ConvertDoubleSlow(value);
  }

  /// <summary>
  /// 非数值类型的转换慢路径：优先派发 __number 元方法，失败时抛出脚本运行时异常。
  /// </summary>
  private static double ConvertDoubleSlow(in MondValue value) {
    if (value.TryDispatch(Metamethod.Number, out var result, value)) {
      if (result.Type != MondValueType.Number) {
        ThrowNumberCastWrongType();
        return double.NaN; // impossible
      }

      return result._numberValue;
    }

    ThrowFailedToCastToNumber(value.Type);
    return double.NaN; // impossible

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void ThrowFailedToCastToNumber(MondValueType type) {
      throw new MondRuntimeException(RuntimeError.FailedCastToNumber, type.GetName());
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void ThrowNumberCastWrongType() {
      throw new MondRuntimeException(RuntimeError.NumberCastWrongType);
    }
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static implicit operator string(in MondValue value) {
    return value.ToString();
  }

  /// <summary>
  /// 加法运算：两个数值走内联快路径，字符串拼接、类型转换与 __add 元方法交给慢路径处理。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator +(in MondValue left, in MondValue right) {
    // 数值加法是热路径，避免进入字符串/元方法分支
    if (left.Type == MondValueType.Number && right.Type == MondValueType.Number)
      return new MondValue(left._numberValue + right._numberValue);

    return AddSlow(left, right);
  }

  /// <summary>
  /// 加法慢路径：依次处理字符串拼接、数值转换和元方法，均不适用时抛出脚本异常。
  /// 字符串拼接会先转成字符串，频繁拼接时注意临时分配。
  /// </summary>
  private static MondValue AddSlow(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.String || right.Type == MondValueType.String)
      return new MondValue(left.ToString() + right.ToString());

    if (left.Type == MondValueType.Number)
      return new MondValue(left._numberValue + (double)right);

    if (left.TryDispatch(Metamethod.Add, out var result, left, right))
      return result;

    if (right.Type == MondValueType.Number)
      return new MondValue((double)left + right._numberValue);

    ThrowCantUseOperatorOnTypes("addition", left.Type, right.Type);
    return Undefined; // impossible
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator -(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Number)
      return new MondValue(left._numberValue - (double)right);

    return SubtractSlow(left, right);
  }

  private static MondValue SubtractSlow(in MondValue left, in MondValue right) {
    if (left.TryDispatch(Metamethod.Sub, out var result, left, right))
      return result;

    if (right.Type == MondValueType.Number)
      return new MondValue((double)left - right._numberValue);

    ThrowCantUseOperatorOnTypes("subtraction", left.Type, right.Type);
    return Undefined; // impossible
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator *(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Number)
      return new MondValue(left._numberValue * (double)right);

    return MultiplySlow(left, right);
  }

  private static MondValue MultiplySlow(in MondValue left, in MondValue right) {
    if (left.TryDispatch(Metamethod.Mul, out var result, left, right))
      return result;

    if (right.Type == MondValueType.Number)
      return new MondValue((double)left * right._numberValue);

    ThrowCantUseOperatorOnTypes("multiplication", left.Type, right.Type);
    return Undefined; // impossible
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator /(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Number)
      return new MondValue(left._numberValue / (double)right);

    return DivideSlow(left, right);
  }

  private static MondValue DivideSlow(in MondValue left, in MondValue right) {
    if (left.TryDispatch(Metamethod.Div, out var result, left, right))
      return result;

    if (right.Type == MondValueType.Number)
      return new MondValue((double)left / right._numberValue);

    ThrowCantUseOperatorOnTypes("division", left.Type, right.Type);
    return Undefined; // impossible
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator %(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Number)
      return new MondValue(left._numberValue % (double)right);

    return ModuloSlow(left, right);
  }

  private static MondValue ModuloSlow(in MondValue left, in MondValue right) {
    if (left.TryDispatch(Metamethod.Mod, out var result, left, right))
      return result;

    if (right.Type == MondValueType.Number)
      return new MondValue((double)left % right._numberValue);

    ThrowCantUseOperatorOnTypes("modulo", left.Type, right.Type);
    return Undefined; // impossible
  }

  /// <summary>
  /// 幂运算：数值直接使用 Math.Pow，对象可通过 __pow 元方法自定义。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public MondValue Pow(in MondValue right) {
    if (Type == MondValueType.Number)
      return new MondValue(Math.Pow(_numberValue, right));

    return PowSlow(right);
  }

  private MondValue PowSlow(in MondValue right) {
    if (TryDispatch(Metamethod.Pow, out var result, this, right))
      return result;

    if (right.Type == MondValueType.Number)
      return new MondValue(Math.Pow(this, right._numberValue));

    ThrowCantUseOperatorOnTypes("exponent", Type, right.Type);
    return Undefined; // impossible
  }

  /// <summary>
  /// 左移运算：对象先尝试 __lshift，否则按整数位移处理。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public MondValue LShift(in MondValue right) {
    if (Type == MondValueType.Object) {
      if (TryDispatch(Metamethod.Lshift, out var result, this, right))
        return result;

      return new MondValue((int)this << (int)right);
    }

    return this << (int)right;
  }

  /// <summary>
  /// 右移运算：对象先尝试 __rshift，否则按整数位移处理。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public MondValue RShift(in MondValue right) {
    if (Type == MondValueType.Object) {
      if (TryDispatch(Metamethod.Rshift, out var result, this, right))
        return result;

      return new MondValue((int)this >> (int)right);
    }

    return this >> (int)right;
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator <<(in MondValue left, int right) {
    if (left.Type == MondValueType.Number)
      return new MondValue((int)left._numberValue << right);

    return LShiftSlow(left, right);
  }

  private static MondValue LShiftSlow(in MondValue left, int right) {
    if (left.Type == MondValueType.Object) {
      if (left.TryDispatch(Metamethod.Lshift, out var result, left, right))
        return result;

      return new MondValue((int)left << right);
    }

    ThrowCantUseOperatorOnTypes("bitwise left shift", left.Type, MondValueType.Number);
    return Undefined; // impossible
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator >> (in MondValue left, int right) {
    if (left.Type == MondValueType.Number)
      return new MondValue((int)left._numberValue >> right);

    return RShiftSlow(left, right);
  }

  private static MondValue RShiftSlow(in MondValue left, int right) {
    if (left.Type == MondValueType.Object) {
      if (left.TryDispatch(Metamethod.Rshift, out var result, left, right))
        return result;

      return new MondValue((int)left >> right);
    }

    ThrowCantUseOperatorOnTypes("bitwise right shift", left.Type, MondValueType.Number);
    return Undefined; // impossible
  }

  /// <summary>
  /// 按位与：数值按整数运算，对象可通过 __and 元方法自定义。
  /// 其余位运算（|、^）采用同样的快路径加元方法回退策略。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator &(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Number)
      return new MondValue((int)left._numberValue & (int)right);

    return AndSlow(left, right);
  }

  private static MondValue AndSlow(in MondValue left, in MondValue right) {
    if (left.TryDispatch(Metamethod.And, out var result, left, right))
      return result;

    if (right.Type == MondValueType.Number)
      return new MondValue((int)left & (int)right._numberValue);

    ThrowCantUseOperatorOnTypes("bitwise and", left.Type, right.Type);
    return Undefined; // impossible
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator |(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Number)
      return new MondValue((int)left._numberValue | (int)right);

    return OrSlow(left, right);
  }

  private static MondValue OrSlow(in MondValue left, in MondValue right) {
    if (left.TryDispatch(Metamethod.Or, out var result, left, right))
      return result;

    if (right.Type == MondValueType.Number)
      return new MondValue((int)left | (int)right._numberValue);

    ThrowCantUseOperatorOnTypes("bitwise or", left.Type, right.Type);
    return Undefined; // impossible
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator ^(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Number)
      return new MondValue((int)left._numberValue ^ (int)right);

    return XorSlow(left, right);
  }

  private static MondValue XorSlow(in MondValue left, in MondValue right) {
    if (left.TryDispatch(Metamethod.Xor, out var result, left, right))
      return result;

    if (right.Type == MondValueType.Number)
      return new MondValue((int)left ^ (int)right._numberValue);

    ThrowCantUseOperatorOnTypes("bitwise xor", left.Type, right.Type);
    return Undefined; // impossible
  }

  /// <summary>
  /// 一元取负：数值直接取反，对象可通过 __neg 自定义，其他类型抛异常。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator -(in MondValue value) {
    if (value.Type == MondValueType.Number)
      return new MondValue(-value._numberValue);

    return NegateSlow(value);
  }

  private static MondValue NegateSlow(in MondValue value) {
    if (value.Type == MondValueType.Object) {
      if (value.TryDispatch(Metamethod.Neg, out var result, value))
        return result;

      return new MondValue(-(double)value);
    }

    ThrowCantUseOperatorOnType("negation", value.Type);
    return Undefined; // impossible
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static MondValue operator ~(in MondValue value) {
    if (value.Type == MondValueType.Number)
      return new MondValue(~(int)value._numberValue);

    return NotSlow(value);
  }

  private static MondValue NotSlow(in MondValue value) {
    if (value.Type == MondValueType.Object) {
      if (value.TryDispatch(Metamethod.Not, out var result, value))
        return result;

      return new MondValue(~(int)value);
    }

    ThrowCantUseOperatorOnType("bitwise not", value.Type);
    return Undefined; // impossible
  }

  /// <summary>
  /// 相等比较，复用脚本的 Equals 语义（含对象 __eq 元方法）。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool operator ==(in MondValue left, in MondValue right) {
    return left.Equals(right);
  }

  /// <summary>
  /// 不等比较：对象可派发 __neq，否则取相等比较的反结果。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool operator !=(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Object)
      if (left.TryDispatch(Metamethod.Neq, out var result, left, right))
        return result;

    return !left.Equals(right);
  }

  /// <summary>
  /// 大于比较：数值与字符串走快路径，对象通过 __gt 自定义，其余比较运算同理。
  /// </summary>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool operator >(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Number && right.Type == MondValueType.Number)
      return left._numberValue > right._numberValue;

    return GreaterThanSlow(left, right);
  }

  private static bool GreaterThanSlow(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.String && right.Type == MondValueType.String)
      return string.Compare(left._stringValue, right._stringValue, StringComparison.Ordinal) > 0;

    if (left.Type == MondValueType.Object)
      if (left.TryDispatch(Metamethod.Gt, out var result, left, right))
        return result;

    ThrowCantUseOperatorOnTypes("relational", left.Type, right.Type);
    return false; // impossible
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool operator >=(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Number && right.Type == MondValueType.Number)
      return left._numberValue >= right._numberValue;

    return GreaterThanEqualSlow(left, right);
  }

  private static bool GreaterThanEqualSlow(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.String && right.Type == MondValueType.String)
      return string.Compare(left._stringValue, right._stringValue, StringComparison.Ordinal) >= 0;

    if (left.Type == MondValueType.Object)
      if (left.TryDispatch(Metamethod.Gte, out var result, left, right))
        return result;

    ThrowCantUseOperatorOnTypes("relational", left.Type, right.Type);
    return false; // impossible
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool operator <(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Number && right.Type == MondValueType.Number)
      return left._numberValue < right._numberValue;

    return LessThanSlow(left, right);
  }

  private static bool LessThanSlow(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.String && right.Type == MondValueType.String)
      return string.Compare(left._stringValue, right._stringValue, StringComparison.Ordinal) < 0;

    if (left.Type == MondValueType.Object)
      if (left.TryDispatch(Metamethod.Lt, out var result, left, right))
        return result;

    ThrowCantUseOperatorOnTypes("relational", left.Type, right.Type);
    return false; // impossible
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool operator <=(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.Number && right.Type == MondValueType.Number)
      return left._numberValue <= right._numberValue;

    return LessThanEqualSlow(left, right);
  }

  private static bool LessThanEqualSlow(in MondValue left, in MondValue right) {
    if (left.Type == MondValueType.String && right.Type == MondValueType.String)
      return string.Compare(left._stringValue, right._stringValue, StringComparison.Ordinal) <= 0;

    if (left.Type == MondValueType.Object)
      if (left.TryDispatch(Metamethod.Lte, out var result, left, right))
        return result;

    ThrowCantUseOperatorOnTypes("relational", left.Type, right.Type);
    return false; // impossible
  }

  /// <summary>
  /// 生成单类型运算符错误；独立方法使热路径保持内联，异常路径不发生内联。
  /// </summary>
  [MethodImpl(MethodImplOptions.NoInlining)]
  private static void ThrowCantUseOperatorOnType(string operation, MondValueType type) {
    throw new MondRuntimeException(RuntimeError.CantUseOperatorOnType, operation, type.GetName());
  }

  /// <summary>
  /// 生成双类型运算符错误，供二元运算慢路径在类型组合不支持时调用。
  /// </summary>
  [MethodImpl(MethodImplOptions.NoInlining)]
  private static void ThrowCantUseOperatorOnTypes(string operation, MondValueType leftType, MondValueType rightType) {
    throw new MondRuntimeException(RuntimeError.CantUseOperatorOnTypes, operation, leftType.GetName(), rightType.GetName());
  }
}
