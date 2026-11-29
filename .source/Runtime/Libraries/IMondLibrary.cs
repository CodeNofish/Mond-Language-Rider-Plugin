using System.Collections.Generic;

namespace Fishwork.Mond.Libraries;

/// <summary>
/// 脚本标准库的单一提供单元：向 MondState 注册一组全局名称到值的映射。
/// 每个实现只负责一类功能（如控制台、JSON、异步），由 MondLibraryManager 统一收集并加载。
/// </summary>
public interface IMondLibrary {
  /// <summary>
  /// 返回该库需要注入到脚本状态中的全局定义。
  /// </summary>
  /// <param name="state">目标脚本状态，可用于读取配置或绑定宿主对象。</param>
  /// <returns>全局名称与对应 MondValue 的键值对集合。</returns>
  IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state);
}
