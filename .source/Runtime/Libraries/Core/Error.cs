using System;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Core;

/// <summary>
/// 为 Mond 脚本提供错误抛出与安全调用能力：主动产生运行时异常，或把函数调用中的异常
/// 封装成普通对象返回，便于脚本在不中断执行流的情况下处理失败。
/// </summary>
[MondModule("Error", true)]
internal static partial class ErrorModule {
  /// <summary>
  /// 以指定消息主动抛出 Mond 运行时异常，用于脚本在校验失败时显式中断执行。
  /// </summary>
  /// <param name="message">展示给脚本调用方的错误信息。</param>
  /// <summary>
  /// Throws a runtime error with the given message.
  /// </summary>
  [MondFunction]
  public static void Error(string message) {
    throw new MondRuntimeException(message);
  }

  /// <summary>
  /// 在受保护的上下文中调用脚本函数，把成功结果或异常消息放进同一个对象返回。
  /// </summary>
  /// <param name="state">用于调用函数并承载脚本上下文的状态。</param>
  /// <param name="function">待调用的函数，非函数值会立即抛出参数错误。</param>
  /// <param name="arguments">原样传递给目标函数的参数。</param>
  /// <returns>成功时含 result 字段，失败时含 error 字段的对象。</returns>
  /// <summary>
  /// Calls the function and returns an object holding either its result or the error it threw.
  /// </summary>
  [MondFunction]
  public static MondValue Try(MondState state, MondValue function, params Span<MondValue> arguments) {
    // 先校验可调用性，避免把类型错误和被调用函数内部的错误混在一起。
    if (function.Type != MondValueType.Function)
      throw new MondRuntimeException("try: first argument must be a function");

    var obj = MondValue.Object();

    // 只向脚本传回异常消息，不重新抛出，保证 try 调用本身不会中断外层流程。
    try {
      var result = state.Call(function, arguments);
      obj["result"] = result;
    } catch (Exception e) {
      obj["error"] = e.Message;
    }

    return obj;
  }
}
