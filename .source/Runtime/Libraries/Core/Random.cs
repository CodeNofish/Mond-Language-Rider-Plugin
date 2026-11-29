using System;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Core;

/// <summary>
/// 暴露给 Mond 脚本的伪随机数生成器类，可选用固定种子获得可复现序列，
/// 常用于游戏逻辑中的随机事件、掉落和演示数据。
/// </summary>
/// <summary>
/// Generates pseudo random numbers, optionally from a fixed seed.
/// </summary>
[MondClass("Random")]
internal partial class RandomClass {
  // 底层 .NET 伪随机生成器；实例长期存活时可保持随机序列的连续性。
  private readonly Random _random;

  /// <summary>
  /// 创建一个使用时间相关种子的生成器，种子不固定时每次运行结果不同。
  /// </summary>
  /// <summary>
  /// Creates a generator, seeded from the given value or from the clock when none is given.
  /// </summary>
  [MondConstructor]
  public RandomClass() {
    _random = new Random();
  }

  /// <summary>
  /// 使用指定种子创建生成器，相同种子可复现同一随机序列，便于回放与测试。
  /// </summary>
  /// <param name="seed">伪随机序列的起始种子。</param>
  /// <summary>
  /// Creates a generator, seeded from the given value or from the clock when none is given.
  /// </summary>
  [MondConstructor]
  public RandomClass(int seed) {
    _random = new Random(seed);
  }

  /// <summary>
  /// 返回下一个非负随机整数，分布范围为 .NET Random 的默认上限。
  /// </summary>
  /// <summary>
  /// Returns a whole number, below maxValue and at or above minValue when those are given.
  /// </summary>
  [MondFunction]
  public int Next() {
    return _random.Next();
  }

  /// <summary>
  /// 返回 [0, maxValue) 范围内的随机整数，适合数组下标等需要排他上限的场景。
  /// </summary>
  /// <param name="maxValue">排他上限，必须大于零。</param>
  /// <summary>
  /// Returns a whole number, below maxValue and at or above minValue when those are given.
  /// </summary>
  [MondFunction]
  public int Next(int maxValue) {
    return _random.Next(maxValue);
  }

  /// <summary>
  /// 返回 [minValue, maxValue) 范围内的随机整数，用于自定义取值区间的游戏数值。
  /// </summary>
  /// <param name="minValue">包含的下界。</param>
  /// <param name="maxValue">排他的上界，必须大于下界。</param>
  /// <summary>
  /// Returns a whole number, below maxValue and at or above minValue when those are given.
  /// </summary>
  [MondFunction]
  public int Next(int minValue, int maxValue) {
    return _random.Next(minValue, maxValue);
  }

  /// <summary>
  /// 返回 [0, 1) 范围内的双精度随机数，常用于概率判断和数值缩放。
  /// </summary>
  /// <summary>
  /// Returns a number from 0 up to but not including 1.
  /// </summary>
  [MondFunction]
  public double NextDouble() {
    return _random.NextDouble();
  }
}
