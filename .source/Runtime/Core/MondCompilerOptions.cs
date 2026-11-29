namespace Fishwork.Mond;

/// <summary>
/// 控制编译时生成多少调试信息：上线包可关闭以减小字节码体积，开发期保留堆栈以便定位脚本错误。
/// </summary>
public enum MondDebugInfoLevel {
  /// <summary>
  /// No debug information.
  /// 不生成调试信息，适合发布包，运行时异常不携带脚本堆栈。
  /// </summary>
  None,

  /// <summary>
  /// Enough debug information for stack traces.
  /// 仅保留堆栈所需信息，默认级别，兼顾报错可定位性与字节码体积。
  /// </summary>
  StackTrace,

  /// <summary>
  /// All debug information. This is the level required to run debuggers properly.
  /// 生成完整调试信息，供编辑器断点调试使用，体积与生成开销最大。
  /// </summary>
  Full
}

/// <summary>
/// 脚本编译配置，决定调试信息量、根作用域与全局变量的交互方式以及起始行号。
/// 通常在加载游戏脚本前创建一次并复用，避免每个脚本都重新配置。
/// </summary>
public class MondCompilerOptions {
  /// <summary>
  /// Specify how much debug information to generate.
  /// 不影响脚本语义，仅影响异常堆栈与调试器可用性。
  /// </summary>
  public MondDebugInfoLevel DebugInfo { get; set; }

  /// <summary>
  /// Force all declarations in the script root to be stored in the global object.
  /// 为 true 时所有根级声明都写入全局表，便于跨脚本共享常量，但会污染全局命名空间。
  /// </summary>
  public bool MakeRootDeclarationsGlobal { get; set; }

  /// <summary>
  /// Make undefined variables resolve to globals.
  /// 为 true 时未声明变量按全局变量处理，可兼容旧脚本，但会掩盖拼写错误。
  /// </summary>
  public bool UseImplicitGlobals { get; set; }

  /// <summary>
  /// Controls the starting line number for scripts. This should only be used when
  /// injecting code into scripts as it allows you to correct the line numbers.
  /// 注入代码片段时设置偏移，让报错行号仍对应原始脚本文件。
  /// </summary>
  public int FirstLineNumber { get; set; }

  /// <summary>
  /// 使用推荐默认值初始化：保留堆栈信息、不提升根声明、不隐式使用全局变量、行号从 1 开始。
  /// </summary>
  public MondCompilerOptions() {
    DebugInfo = MondDebugInfoLevel.StackTrace;
    MakeRootDeclarationsGlobal = false;
    UseImplicitGlobals = false;
    FirstLineNumber = 1;
  }
}
