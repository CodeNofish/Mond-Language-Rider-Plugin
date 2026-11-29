using System;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Core;

/// <summary>
/// 向 Mond 脚本暴露常用数学函数与 PI、E 常量，覆盖三角函数、对数、幂运算和取整等，
/// 适合游戏逻辑中的数值计算与插值处理。
/// </summary>
/// <summary>
/// Common mathematical functions, along with the constants PI and E.
/// </summary>
[MondModule("Math")]
internal static partial class MathModule {
  /// <summary>
  /// 由绑定生成器使用的库对象扩展入口，负责在模块对象上补充数学常量。
  /// </summary>
  partial class Library {
    /// <summary>
    /// 把 PI 和 E 写入模块对象，使脚本可以像访问字段一样读取常量。
    /// </summary>
    /// <param name="obj">待注入常量的模块对象。</param>
    partial void ModifyObject(MondValue obj) {
      obj["PI"] = Math.PI;
      obj["E"] = Math.E;
    }
  }

  /// <summary>
  /// Returns the value without its sign.
  /// </summary>
  [MondFunction]
  public static double Abs(double value) {
    return Math.Abs(value);
  }

  /// <summary>
  /// Returns the angle in radians whose cosine is the given value.
  /// </summary>
  [MondFunction]
  public static double Acos(double d) {
    return Math.Acos(d);
  }

  /// <summary>
  /// Returns the angle in radians whose sine is the given value.
  /// </summary>
  [MondFunction]
  public static double Asin(double d) {
    return Math.Asin(d);
  }

  /// <summary>
  /// Returns the angle in radians whose tangent is the given value.
  /// </summary>
  [MondFunction]
  public static double Atan(double d) {
    return Math.Atan(d);
  }

  /// <summary>
  /// Returns the angle in radians to the point (x, y), using both signs to pick the quadrant.
  /// </summary>
  [MondFunction]
  public static double Atan2(double y, double x) {
    return Math.Atan2(y, x);
  }

  /// <summary>
  /// Rounds the value up to the nearest whole number.
  /// </summary>
  [MondFunction]
  public static double Ceiling(double d) {
    return Math.Ceiling(d);
  }

  /// <summary>
  /// 把数值限制在指定区间内，常用于血量、进度和插值参数的边界保护。
  /// </summary>
  /// <param name="value">待限制的数值。</param>
  /// <param name="min">区间下界。</param>
  /// <param name="max">区间上界。</param>
  /// <returns>落在 [min, max] 内的数值。</returns>
  /// <summary>
  /// Returns the value limited to the range between min and max.
  /// </summary>
  [MondFunction]
  public static double Clamp(double value, double min, double max) {
    // 先处理两端越界，正常值直接返回，避免不必要的计算。
    if (value < min) return min;
    if (value > max) return max;
    return value;
  }

  /// <summary>
  /// Returns the cosine of an angle given in radians.
  /// </summary>
  [MondFunction]
  public static double Cos(double d) {
    return Math.Cos(d);
  }

  /// <summary>
  /// Returns the hyperbolic cosine of the value.
  /// </summary>
  [MondFunction]
  public static double Cosh(double d) {
    return Math.Cosh(d);
  }

  /// <summary>
  /// Returns E raised to the given power.
  /// </summary>
  [MondFunction]
  public static double Exp(double d) {
    return Math.Exp(d);
  }

  /// <summary>
  /// Rounds the value down to the nearest whole number.
  /// </summary>
  [MondFunction]
  public static double Floor(double d) {
    return Math.Floor(d);
  }

  /// <summary>
  /// 返回自然对数（以 E 为底），用于增长曲线和概率计算。
  /// </summary>
  /// <summary>
  /// Returns the logarithm of the value, in base E unless another base is given.
  /// </summary>
  [MondFunction]
  public static double Log(double d) {
    return Math.Log(d);
  }

  /// <summary>
  /// 返回指定底数的对数，供脚本计算数量级或自定义缩放曲线。
  /// </summary>
  /// <param name="b">对数底数，必须为正数且不等于 1。</param>
  /// <summary>
  /// Returns the logarithm of the value, in base E unless another base is given.
  /// </summary>
  [MondFunction]
  public static double Log(double d, double b) {
    return Math.Log(d, b);
  }

  /// <summary>
  /// Returns the base 10 logarithm of the value.
  /// </summary>
  [MondFunction]
  public static double Log10(double d) {
    return Math.Log10(d);
  }

  /// <summary>
  /// Returns the larger of the two values.
  /// </summary>
  [MondFunction]
  public static double Max(double x, double y) {
    return Math.Max(x, y);
  }

  /// <summary>
  /// Returns the smaller of the two values.
  /// </summary>
  [MondFunction]
  public static double Min(double x, double y) {
    return Math.Min(x, y);
  }

  /// <summary>
  /// Returns x raised to the power of y.
  /// </summary>
  [MondFunction]
  public static double Pow(double x, double y) {
    return Math.Pow(x, y);
  }

  /// <summary>
  /// Rounds the value to the nearest whole number.
  /// </summary>
  [MondFunction]
  public static double Round(double d) {
    return Math.Round(d);
  }

  /// <summary>
  /// Returns -1, 0, or 1 depending on the sign of the value.
  /// </summary>
  [MondFunction]
  public static double Sign(double d) {
    return Math.Sign(d);
  }

  /// <summary>
  /// Returns the sine of an angle given in radians.
  /// </summary>
  [MondFunction]
  public static double Sin(double d) {
    return Math.Sin(d);
  }

  /// <summary>
  /// Returns the hyperbolic sine of the value.
  /// </summary>
  [MondFunction]
  public static double Sinh(double d) {
    return Math.Sinh(d);
  }

  /// <summary>
  /// Returns the square root of the value.
  /// </summary>
  [MondFunction]
  public static double Sqrt(double d) {
    return Math.Sqrt(d);
  }

  /// <summary>
  /// Returns the tangent of an angle given in radians.
  /// </summary>
  [MondFunction]
  public static double Tan(double d) {
    return Math.Tan(d);
  }

  /// <summary>
  /// Returns the hyperbolic tangent of the value.
  /// </summary>
  [MondFunction]
  public static double Tanh(double d) {
    return Math.Tanh(d);
  }

  /// <summary>
  /// Discards the fractional part of the value.
  /// </summary>
  [MondFunction]
  public static double Truncate(double d) {
    return Math.Truncate(d);
  }
}
