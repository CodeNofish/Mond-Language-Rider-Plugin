using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Fishwork.Mond.Debugger;
using Fishwork.Mond.Libraries;
using Fishwork.Mond.VirtualMachine;


namespace Fishwork.Mond;

/// <summary>
/// 静态宿主函数签名，供绑定层把 C# 方法暴露给脚本；参数使用 Span 以减少调用时的数组分配。
/// </summary>
public delegate MondValue MondFunction(MondState state, params Span<MondValue> arguments);

/// <summary>
/// 一个独立的脚本执行环境：持有虚拟机、全局表、编译选项与已加载的库。
/// 游戏中通常按关卡或按脚本上下文各建一个实例，脚本间状态互不干扰。
/// </summary>
public class MondState {
  private readonly Machine _machine;
  private readonly Dictionary<string, MondValue> _prototypeCache;
  private MondLibraryManager _libraries;
  private bool _librariesLoaded;

  /// <summary>
  /// 创建带默认编译选项和标准库的状态实例。
  /// </summary>
  public MondState() {
    _machine = new Machine(this);
    _prototypeCache = new Dictionary<string, MondValue>();
    _librariesLoaded = false;

    Options = new MondCompilerOptions();

    Libraries = new MondLibraryManager {
      new StandardLibraries()
    };
  }

  /// <summary>
  /// Gets or sets the options to use when compiling scripts with <c>Run</c>.
  /// 应在首次执行脚本前设置，后续修改只影响新编译的脚本，不改变已加载程序。
  /// </summary>
  public MondCompilerOptions Options { get; set; }

  /// <summary>
  /// Gets or sets the libraries to load into the state.
  /// 注册宿主自定义库；一旦库完成加载便锁定，防止运行中替换导致脚本状态不一致。
  /// </summary>
  public MondLibraryManager Libraries {
    get => _libraries;
    set {
      // 库已注入全局表后不允许再替换，避免重复定义或引用失效
      if (_librariesLoaded)
        throw new InvalidOperationException(MondLibraryManager.LockedError);

      _libraries = value;
    }
  }

  /// <summary>
  /// Gets or sets the debugger that is currently attached to the state.
  /// 一个调试器实例同一时间只能附着到一个状态；NO_DEBUG 构建下相关访问抛异常。
  /// </summary>
  public MondDebugger Debugger {
#if !NO_DEBUG
    get => _machine.Debugger;
    set {
      // 先解除旧调试器，避免两个状态同时持有同一实例
      _machine.Debugger?.Detach();

      if (value != null && !value.TryAttach())
        throw new InvalidOperationException("Debuggers cannot be attached to more than one state at a time");

      _machine.Debugger = value;
    }
#else
            get => throw new NotSupportedException("Mond was built without debug support.");
            set => throw new NotSupportedException("Mond was built without debug support.");
#endif
  }

  /// <summary>
  /// Gets or sets global values in the state.
  /// 直接读写虚拟机全局表，可用于注入宿主数据或读取脚本导出的结果。
  /// </summary>
  public MondValue this[MondValue index] {
    get => _machine.Global[index];
    set => _machine.Global[index] = value;
  }

  /// <summary>
  /// Gets the global object that holds global values for the state.
  /// 返回脚本全局对象本身，可传给绑定 API 做进一步操作。
  /// </summary>
  public MondValue Global => _machine.Global;

  /// <summary>
  /// Compiles and runs a Mond script from source code.
  /// 每次调用都会重新编译；同一脚本反复执行时请先用 Compile 预编译再用 Load。
  /// </summary>
  public MondValue Run(string sourceCode, string fileName = null) {
    EnsureLibrariesLoaded();

    // 库定义拼接在脚本前面，因此把起始行号归零以抵消前缀带来的偏移
    if (Libraries != null) {
      Options.FirstLineNumber = 0;
      sourceCode = Libraries.Definitions + sourceCode;
    }

    var program = MondProgram.Compile(sourceCode, fileName, Options);

    return Load(program);
  }

  /// <summary>
  /// Runs a precompiled Mond script.
  /// 热更新或重复执行时优先使用该重载，避免重复编译；同一程序可在本状态中多次加载。
  /// </summary>
  public MondValue Load(MondProgram program) {
    EnsureLibrariesLoaded();

    return _machine.Load(program);
  }

  /// <summary>
  /// Calls a Mond function.
  /// 用于宿主触发脚本回调，如技能命中、UI 事件；function 必须是脚本函数或可调用对象。
  /// </summary>
  public MondValue Call(MondValue function, params Span<MondValue> arguments) {
    return _machine.Call(function, arguments);
  }

  /// <summary>
  /// Loads the libraries if they weren't already loaded.
  /// 幂等方法：首次执行脚本前注入库定义，后续调用直接返回，保证库只加载一次。
  /// </summary>
  public void EnsureLibrariesLoaded() {
    // 已加载则跳过，避免在每帧调用脚本时重复检查库定义
    if (_librariesLoaded)
      return;

    if (Libraries == null) {
      _librariesLoaded = true;
      return;
    }

    Libraries.Load(this, libs => {
      var requireLib = libs.Get<RequireLibrary>();

      if (requireLib != null)
        requireLib.Options = Options;
    });

    _librariesLoaded = true;
  }

  /// <summary>
  /// Gets the file name of the currently running script.
  /// 用于日志或调试器展示当前执行位置，未执行脚本时可能为空。
  /// </summary>
  public string CurrentScript => _machine.CurrentScript;

  /// <summary>
  /// Finds the generated prototype for a bound class.
  /// 由绑定层内部调用，按名称从缓存中查找已生成的原型；不要在业务代码中直接依赖。
  /// </summary>
  [EditorBrowsable(EditorBrowsableState.Never)]
  public bool TryFindPrototype(string name, out MondValue prototype) {
    if (string.IsNullOrWhiteSpace(name))
      throw new ArgumentNullException(nameof(name));

    return _prototypeCache.TryGetValue(name, out prototype);
  }

  /// <summary>
  /// Adds a generated prototype for a bound class.
  /// 由绑定层内部调用，注册同名原型失败时返回 false，保证一个名称只缓存一份原型。
  /// </summary>
  [EditorBrowsable(EditorBrowsableState.Never)]
  public bool TryAddPrototype(string name, MondValue value) {
    if (string.IsNullOrWhiteSpace(name))
      throw new ArgumentNullException(nameof(name));

    if (value.Type != MondValueType.Object)
      throw new ArgumentException("Prototype value must be an object.", nameof(value));

    return _prototypeCache.TryAdd(name, value);
  }
}
