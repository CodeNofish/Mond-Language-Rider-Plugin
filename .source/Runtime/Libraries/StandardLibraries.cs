using System.Collections.Generic;
using System.Linq;

namespace Fishwork.Mond.Libraries;

/// <summary>
/// Contains all of the libraries defined in Mond.
/// 中文概述：集中装配脚本运行时默认可用的标准库，涵盖核心函数、控制台、JSON 与异步支持。
/// Create 会依次调用各子集合的工厂，宿主一次加载即可获得完整的基础脚本能力。
/// </summary>
public class StandardLibraries : IMondLibraryCollection {
  /// <summary>
  /// 创建默认标准库集合，顺序为核心库、控制台、JSON 与异步库。
  /// </summary>
  /// <param name="state">即将加载这些库的脚本状态。</param>
  /// <returns>由各子集合展开得到的库序列。</returns>
  public IEnumerable<IMondLibrary> Create(MondState state) {
    // 核心库优先，确保注册其他库时 error/require 等基础函数已存在。
    var libraries = new IMondLibraryCollection[] {
      new CoreLibraries(),
      new ConsoleLibraries(),
      new JsonLibraries(),
      new AsyncLibraries()
    };

    // SelectMany 延迟展开，实际枚举时才创建具体库实例。
    return libraries.SelectMany(l => l.Create(state));
  }
}
