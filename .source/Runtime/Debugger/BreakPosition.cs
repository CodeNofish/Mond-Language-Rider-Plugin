namespace Fishwork.Mond.Debugger;

/// <summary>
/// 断点命中位置的不可变记录：同时保存程序标识/路径与命中的源码行列范围。
/// 调试器在状态变更时构造它，供客户端把虚拟机地址映射回可展示的源码位置。
/// </summary>
internal readonly struct BreakPosition {
  /// <summary>
  /// 命中断点在调试器程序表中的索引，客户端据此定位具体的 MondProgram。
  /// </summary>
  public int ProgramId { get; }

  /// <summary>
  /// 命中程序的源文件路径；没有调试信息时可能为 null。
  /// </summary>
  public string ProgramPath { get; }

  /// <summary>
  /// 命中语句的起始行号，从 1 开始；未知位置时为 -1。
  /// </summary>
  public int StartLine { get; }

  /// <summary>
  /// 命中语句的起始列号；未知位置时为 -1。
  /// </summary>
  public int StartColumn { get; }

  /// <summary>
  /// 命中语句的结束行号；仅有位置信息而无语句信息时与起始行相同。
  /// </summary>
  public int EndLine { get; }

  /// <summary>
  /// 命中语句的结束列号；编辑器可据此高亮整条语句。
  /// </summary>
  public int EndColumn { get; }

  /// <summary>
  /// 根据程序标识和源码范围创建断点位置快照。
  /// </summary>
  /// <param name="programId">程序在调试器程序表中的索引。</param>
  /// <param name="programPath">程序源文件路径，可为 null。</param>
  /// <param name="startLine">起始行号。</param>
  /// <param name="startColumn">起始列号。</param>
  /// <param name="endLine">结束行号。</param>
  /// <param name="endColumn">结束列号。</param>
  public BreakPosition(int programId, string programPath, int startLine, int startColumn, int endLine, int endColumn) {
    ProgramId = programId;
    ProgramPath = programPath;
    StartLine = startLine;
    StartColumn = startColumn;
    EndLine = endLine;
    EndColumn = endColumn;
  }
}
