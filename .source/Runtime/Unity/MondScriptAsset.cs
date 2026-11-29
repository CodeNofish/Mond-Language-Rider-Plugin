using UnityEngine;

namespace Fishwork.Mond {

  /// <summary>
  /// 表示一份 Mond 脚本文本资产
  /// </summary>
  /// <remarks>
  /// 由 MondTextImporter 从 .mnd / .mond 文件生成。Source 保存原始脚本文本，
  /// 运行时可通过 Compile 得到 MondProgram；导入阶段之外不应修改 Source。
  /// </remarks>
  public sealed class MondScriptAsset : ScriptableObject {
    [SerializeField] 
    private string source = string.Empty;

    /// <summary>
    /// 获取脚本文本
    /// </summary>
    public string Source => source;

    /// <summary>
    /// 获取脚本行数
    /// </summary>
    public int LineCount => string.IsNullOrEmpty(source) ? 0 : source.Split('\n').Length;

    /// <summary>
    /// 设置脚本文本，仅由导入器在导入阶段调用
    /// </summary>
    /// <param name="source">从 .mnd / .mond 文件读取的原始文本</param>
    internal void SetSource(string source) {
      this.source = source ?? string.Empty;
    }

    /// <summary>
    /// 把脚本文本编译为可执行程序
    /// </summary>
    /// <returns>编译得到的 MondProgram</returns>
    public MondProgram Compile() {
      return MondProgram.Compile(source, name);
    }
  }

}
