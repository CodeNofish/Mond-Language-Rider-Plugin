namespace Fishwork.Mond.Debugger;

/// <summary>
/// 断点命中后虚拟机应采用的恢复执行方式：继续运行、进入、跳过或跳出当前函数。
/// </summary>
public enum MondDebugAction {
  /// <summary>
  /// Run the program normally.
  /// </summary>
  Run,

  /// <summary>
  /// Runs until another statement starts.
  /// </summary>
  StepInto,

  /// <summary>
  /// Runs until another statement starts in the current function.
  /// </summary>
  StepOver,

  /// <summary>
  /// Runs until the current function returns.
  /// </summary>
  StepOut
}
