using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Core;

/// <summary>
/// 实现 Mond 脚本的模块加载入口，结合宿主提供的解析器和加载器按路径加载脚本，
/// 通过状态级缓存保证同一模块只初始化一次，并支持循环依赖。
/// </summary>
[MondModule("Require", true)]
internal partial class RequireModule {
  // 宿主注入的模块解析与加载配置，决定如何查找、编译和读取脚本文件。
  private readonly RequireLibrary _require;

  /// <summary>
  /// 用宿主提供的模块配置构造 Require 模块，缺失配置时立即报错以避免后续调用失败。
  /// </summary>
  /// <param name="require">包含解析器、加载器及搜索目录的配置对象。</param>
  public RequireModule(RequireLibrary require) {
    _require = require ?? throw new ArgumentNullException(nameof(require));
  }

  /// <summary>
  /// 加载另一个脚本并返回其导出对象；模块按解析后的名称缓存，重复调用不会重复执行。
  /// </summary>
  /// <param name="state">当前脚本状态，同时承载模块缓存和编译选项。</param>
  /// <param name="fileName">脚本模块名或路径，由宿主解析器决定最终定位。</param>
  /// <returns>模块导出的对象；加载或执行失败时清除缓存并抛出异常。</returns>
  /// <summary>
  /// Loads another script and returns its exports, reusing the result on later calls.
  /// </summary>
  [MondFunction]
  public MondValue Require(MondState state, string fileName) {
    if (_require.Resolver == null)
      throw new MondRuntimeException("require: module resolver is not set");
    if (_require.Loader == null)
      throw new MondRuntimeException("require: module loader is not set");

    const string cacheObjectName = "__modules";

    MondValue cacheObject;

    // 缓存对象挂在脚本状态上，使同一状态下不同位置的 require 共享模块实例。
    // make sure we have somewhere to cache modules
    if (state[cacheObjectName].Type != MondValueType.Object) {
      cacheObject = MondValue.Object(state);
      state[cacheObjectName] = cacheObject;
    } else {
      cacheObject = state[cacheObjectName];
    }

    // 当前脚本所在目录排在前面，让相对于调用脚本的模块路径优先被解析到。
    // gather search directories
    IEnumerable<string> searchDirectories =
      _require.SearchDirectories ?? Array.Empty<string>();

    if (_require.SearchBesideScript) {
      var currentDir = Path.GetDirectoryName(state.CurrentScript);
      searchDirectories = Enumerable.Repeat(currentDir, 1)
        .Concat(searchDirectories);
    }

    // 先解析为规范名称再查缓存，避免同一模块的多种写法被重复加载。
    // resolve the module name so we have a consistent caching key
    var resovledName = _require.Resolver(fileName, searchDirectories);

    // 已初始化的模块直接复用导出对象，不重复编译脚本。
    // return cached module if it exists
    var cachedExports = cacheObject[resovledName];
    if (cachedExports.Type == MondValueType.Object)
      return cachedExports;

    // create a new object to store the exports
    var exports = MondValue.Object(state);

    // 立即写入空导出对象，使循环依赖在模块执行期间也能取到同一实例。
    // instantly cache it so we can have circular dependencies
    cacheObject[resovledName] = exports;

    try {
      var moduleSource = _require.Loader(resovledName);

      // 把模块源码包装成接收 exports 的函数，让脚本直接向传入对象写入导出成员。
      // wrap the module script in a function so we can pass out exports object to it
      var source = _require.Definitions + "return fun (exports) {\n" + moduleSource + "\n return exports; };";

      // 首行设为 -1 抵消包装函数占用的一行，使报错行号与原始模块脚本一致。
      var options = new MondCompilerOptions {
        FirstLineNumber = -1
      };

      var requireOptions = _require.Options;
      if (requireOptions != null) {
        options.DebugInfo = requireOptions.DebugInfo;
        options.MakeRootDeclarationsGlobal = requireOptions.MakeRootDeclarationsGlobal;
        options.UseImplicitGlobals = requireOptions.UseImplicitGlobals;
      }

      var program = MondProgram.Compile(source, resovledName, options);
      var initializer = state.Load(program);

      var result = state.Call(initializer, exports);

      // 模块必须返回对象，否则脚本调用方拿不到约定的导出成员集合。
      if (result.Type != MondValueType.Object)
        throw new MondRuntimeException("require: module must return an object (`{0}`)", fileName);

      // 返回新对象时合并其成员、原型和锁定状态，保持缓存对象始终是唯一导出入口。
      if (!ReferenceEquals(exports.AsDictionary, result.AsDictionary)) {
        // module returned a different object, merge with ours
        foreach (var kv in result.AsDictionary) {
          var key = kv.Key;
          var value = kv.Value;

          exports[key] = value;
        }

        exports.Prototype = result.Prototype;

        if (result.IsLocked)
          exports.Lock();
      }
    // 加载或初始化失败时清除半成品缓存，保证下一次 require 可以重新尝试。
    } catch {
      // if something goes wrong, remove the entry from the cache
      cacheObject[resovledName] = MondValue.Undefined;
      throw;
    }

    return exports;
  }
}
