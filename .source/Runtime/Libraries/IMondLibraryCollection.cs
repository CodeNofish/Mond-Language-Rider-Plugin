using System.Collections.Generic;

namespace Fishwork.Mond.Libraries;

/// <summary>
/// 标准库工厂接口：按脚本状态创建一组 IMondLibrary，使库的装配可以依赖宿主环境。
/// </summary>
public interface IMondLibraryCollection {
  /// <summary>
  /// 为指定脚本状态创建库实例集合。
  /// </summary>
  /// <param name="state">即将加载这些库的脚本状态。</param>
  /// <returns>可被 MondLibraryManager 注册到状态中的库序列。</returns>
  IEnumerable<IMondLibrary> Create(MondState state);
}
