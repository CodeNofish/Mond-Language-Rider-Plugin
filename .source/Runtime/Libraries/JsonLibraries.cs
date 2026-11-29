using System.Collections.Generic;
using Fishwork.Mond.Libraries.Json;

namespace Fishwork.Mond.Libraries;

/// <summary>
/// Contains all of the JSON related libraries.
/// 中文概述：JSON 库的集合工厂，负责把 json 序列化/反序列化能力接入脚本状态。
/// </summary>
public class JsonLibraries : IMondLibraryCollection {
  /// <summary>
  /// 创建唯一的 JSON 库实例。
  /// </summary>
  /// <param name="state">即将加载该库的脚本状态。</param>
  /// <returns>仅包含 JsonLibrary 的序列。</returns>
  public IEnumerable<IMondLibrary> Create(MondState state) {
    yield return new JsonLibrary();
  }
}

/// <summary>
/// Library containing functions for serializing and deserializing JSON.
/// 中文概述：json 编解码库的薄封装，把 JsonModule 提供的函数以全局定义形式注册到脚本状态。
/// </summary>
public class JsonLibrary : IMondLibrary {
  /// <summary>
  /// 返回 JsonModule 暴露的全局函数定义。
  /// </summary>
  /// <param name="state">目标脚本状态。</param>
  /// <returns>json 相关函数的名称与值集合。</returns>
  public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state) {
    return new JsonModule.Library().GetDefinitions(state);
  }
}
