using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Fishwork.Mond.Libraries;

/// <summary>
/// 管理脚本状态的库注册流程：收集库工厂、加载全局定义、生成 __declare_globals 声明，
/// 并在加载前允许宿主注册配置回调。加载完成后即锁定，避免运行时定义集合发生变化。
/// </summary>
public class MondLibraryManager : IEnumerable<IMondLibraryCollection> {
  /// <summary>
  /// 库集合已锁定时的统一错误文本，供 Add/Configure 在加载后拒绝修改。
  /// </summary>
  public const string LockedError = "Libraries have been loaded and can no longer be changed";

  private readonly List<IMondLibraryCollection> _factories;
  // 首次 Load 即置为 true，之后注册表不再变化。
  private bool _locked;

  private Action<MondLibraryCollection> _configAction;

  /// <summary>
  /// 创建空的管理器：尚无库工厂，也未注册配置回调。
  /// </summary>
  public MondLibraryManager() {
    _factories = new List<IMondLibraryCollection>();
    _locked = false;

    _configAction = null;
  }

  /// <summary>
  /// Gets the definition string for the libraries. Will only be
  /// set after the first call to <c>Load</c>.
  /// 中文说明：该字符串是 __declare_globals 声明，供编译器识别已由宿主注入的全局变量。
  /// </summary>
  public string Definitions { get; private set; }

  /// <summary>
  /// Adds a configuration action to the instance.
  /// 中文说明：可在 Load 之前多次调用，回调会在库加载完成后按注册顺序执行。
  /// </summary>
  /// <param name="configAction">用于调整已加载库的回调，不能为空。</param>
  /// <returns>当前管理器，便于链式注册。</returns>
  public MondLibraryManager Configure(Action<MondLibraryCollection> configAction) {
    if (configAction == null)
      throw new ArgumentNullException(nameof(configAction));

    // 加载开始后定义集合固定，不能再注册回调。
    if (_locked)
      throw new InvalidOperationException(LockedError);

    if (_configAction == null)
      _configAction = configAction;
    else
      // 多播委托保证所有回调按注册顺序执行。
      _configAction += configAction;

    return this;
  }

  /// <summary>
  /// Loads the libraries into a given state.
  /// 中文概述：创建库实例并注册全部全局定义，重复名称会立即报错；首次加载生成定义声明，
  /// 随后依次注入 require 的默认值、实例配置回调和本次调用的配置回调。
  /// </summary>
  /// <param name="state">要注入库定义的脚本状态。</param>
  /// <param name="configAction">仅本次加载使用的配置回调，在实例回调之后执行。</param>
  public void Load(MondState state, Action<MondLibraryCollection> configAction = null) {
    // 开始加载即锁定注册表，定义集合此后固定。
    _locked = true;

    if (state == null)
      throw new ArgumentNullException(nameof(state));

    var definitionNames = new HashSet<string>();

    // 先实例化所有库，避免延迟枚举期间注册表被再次修改。
    var libraries = _factories
      .SelectMany(f => f.Create(state))
      .ToList();

    // 同类型库只注册一次，防止重复注入相同定义。
    var definitions = libraries
      .Distinct(new MondLibraryEqualityComparer())
      .SelectMany(l => l.GetDefinitions(state));

    // copy definitions into state
    foreach (var definition in definitions) {
      var key = definition.Key;
      var value = definition.Value;

      // 名称冲突会让脚本拿到不确定定义，必须在注册前终止。
      if (!definitionNames.Add(key))
        throw new Exception(string.Format("Duplicate definition for '{0}'", key));

      state[key] = value;
    }

    if (Definitions == null)
      // create the definitions string
      // 声明字符串只生成一次，后续状态复用同一份定义。
      Definitions = MakeDefinitionString(definitionNames);

    var libraryCollection = new MondLibraryCollection(libraries);

    // set default require definitions
    // require 需要知道哪些全局变量由宿主提供，避免编译模块时误报。
    var require = libraryCollection.Get<RequireLibrary>();
    if (require != null) require.Definitions = Definitions;

    // call instance config action
    // 先执行实例级回调，再执行本次 Load 传入的回调。
    _configAction?.Invoke(libraryCollection);

    // call config action
    configAction?.Invoke(libraryCollection);
  }

  /// <summary>
  /// 根据全局名称集合生成 __declare_globals 声明，供脚本编译器识别宿主注入的变量。
  /// </summary>
  /// <param name="definitions">已注册的全局名称集合。</param>
  /// <returns>以分号结尾的声明字符串；集合为空时返回换行。</returns>
  private static string MakeDefinitionString(ICollection<string> definitions) {
    if (definitions.Count == 0)
      return "\n";

    var sb = new StringBuilder();

    // 声明所有宿主全局，避免编译器把它们当成未定义变量。
    sb.Append("__declare_globals ");

    var first = true;
    foreach (var d in definitions) {
      if (first)
        first = false;
      else
        sb.Append(", ");

      sb.Append(d);
    }

    sb.AppendLine(";");

    return sb.ToString();
  }

  /// <summary>
  /// 注册一个库集合工厂；必须在首次 Load 之前调用。
  /// </summary>
  /// <param name="item">要添加的工厂，不能为空。</param>
  public void Add(IMondLibraryCollection item) {
    if (item == null)
      throw new ArgumentNullException(nameof(item));

    if (_locked)
      throw new InvalidOperationException(LockedError);

    _factories.Add(item);
  }

  /// <summary>
  /// 注册单个库，内部会包装成只产生该库的集合工厂。
  /// </summary>
  /// <param name="item">要添加的库，不能为空。</param>
  public void Add(IMondLibrary item) {
    if (item == null)
      throw new ArgumentNullException(nameof(item));

    if (_locked)
      throw new InvalidOperationException(LockedError);

    _factories.Add(new SingleLibraryCollection(item));
  }

  /// <summary>
  /// 按注册顺序枚举库工厂。
  /// </summary>
  public IEnumerator<IMondLibraryCollection> GetEnumerator() {
    return _factories.GetEnumerator();
  }

  IEnumerator IEnumerable.GetEnumerator() {
    return GetEnumerator();
  }

  /// <summary>
  /// 按库的具体类型判重，使同一类型的库只被加载一次。
  /// </summary>
  private class MondLibraryEqualityComparer : IEqualityComparer<IMondLibrary> {
    /// <summary>
    /// 仅按具体类型比较，忽略库实例自身的状态。
    /// </summary>
    public bool Equals(IMondLibrary x, IMondLibrary y) {
      return x.GetType() == y.GetType();
    }

    /// <summary>
    /// 返回库具体类型的哈希码，与 Equals 的判重规则保持一致。
    /// </summary>
    public int GetHashCode(IMondLibrary obj) {
      return obj.GetType().GetHashCode();
    }
  }

  /// <summary>
  /// 把单个库包装成集合工厂，便于与多库集合统一管理。
  /// </summary>
  private class SingleLibraryCollection : IMondLibraryCollection {
    private readonly IMondLibrary _library;

    /// <summary>
    /// 创建包装器并校验库实例非空。
    /// </summary>
    /// <param name="library">要包装的库。</param>
    public SingleLibraryCollection(IMondLibrary library) {
      if (library == null)
        throw new ArgumentNullException(nameof(library));

      _library = library;
    }

    /// <summary>
    /// 只产生被包装的那一个库实例。
    /// </summary>
    /// <param name="state">目标脚本状态，此处无需使用。</param>
    /// <returns>仅包含单个库的序列。</returns>
    public IEnumerable<IMondLibrary> Create(MondState state) {
      yield return _library;
    }
  }
}

/// <summary>
/// 已加载库的只读视图，供配置回调查找特定库或遍历全部库。
/// </summary>
public class MondLibraryCollection : IEnumerable<IMondLibrary> {
  private readonly List<IMondLibrary> _libraries;

  /// <summary>
  /// 由已创建的库列表构造视图，仅供管理器内部调用。
  /// </summary>
  /// <param name="libraries">已加载的库列表。</param>
  internal MondLibraryCollection(List<IMondLibrary> libraries) {
    _libraries = libraries;
  }

  /// <summary>
  /// 按类型查找已加载的库。
  /// </summary>
  /// <typeparam name="T">要查找的库类型。</typeparam>
  /// <returns>第一个匹配的库；不存在时为 null。</returns>
  public T Get<T>() where T : IMondLibrary {
    return _libraries.OfType<T>().FirstOrDefault();
  }

  /// <summary>
  /// 按加载顺序枚举全部库。
  /// </summary>
  public IEnumerator<IMondLibrary> GetEnumerator() {
    return _libraries.GetEnumerator();
  }

  IEnumerator IEnumerable.GetEnumerator() {
    return GetEnumerator();
  }
}
