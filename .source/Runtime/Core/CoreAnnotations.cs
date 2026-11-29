/*
 * Copyright 2007-2011 JetBrains s.r.o.
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 * http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using System;
using System.Collections.Generic;

namespace JetBrains.Annotations;

/// <summary>
/// Indicates that marked element should be localized or not.
/// 供 IDE 静态分析使用的标注，标明脚本常量或提示文本是否需要本地化，不影响运行时行为。
/// </summary>
[AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
internal sealed class LocalizationRequiredAttribute : Attribute {
  /// <summary>
  /// Initializes a new instance of the <see cref="LocalizationRequiredAttribute"/> class.
  /// 按给定开关构造标注。
  /// </summary>
  /// <param name="required"><c>true</c> if a element should be localized; otherwise, <c>false</c>.</param>
  public LocalizationRequiredAttribute(bool required) {
    Required = required;
  }

  /// <summary>
  /// Gets a value indicating whether a element should be localized.
  /// <value><c>true</c> if a element should be localized; otherwise, <c>false</c>.</value>
  /// </summary>
  public bool Required { get; set; }

  /// <summary>
  /// Returns whether the value of the given object is equal to the current <see cref="LocalizationRequiredAttribute"/>.
  /// </summary>
  /// <param name="obj">The object to test the value equality of. </param>
  /// <returns>
  /// <c>true</c> if the value of the given object is equal to that of the current; otherwise, <c>false</c>.
  /// </returns>
  public override bool Equals(object obj) {
    var attribute = obj as LocalizationRequiredAttribute;
    return attribute != null && attribute.Required == Required;
  }

  /// <summary>
  /// Returns the hash code for this instance.
  /// </summary>
  /// <returns>A hash code for the current <see cref="LocalizationRequiredAttribute"/>.</returns>
  public override int GetHashCode() {
    return base.GetHashCode();
  }
}

/// <summary>
/// Indicates that marked method builds string by format pattern and (optional) arguments. 
/// Parameter, which contains format string, should be given in constructor.
/// The format string should be in <see cref="string.Format(IFormatProvider,string,object[])"/> -like form
/// IDE 静态分析用：标明构造函数的某个参数是格式串，可从调用处检查占位符与参数个数是否匹配。
/// </summary>
[AttributeUsage(AttributeTargets.Constructor | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
internal sealed class StringFormatMethodAttribute : Attribute {
  private readonly string myFormatParameterName;

  /// <summary>
  /// Initializes new instance of StringFormatMethodAttribute
  /// </summary>
  /// <param name="formatParameterName">Specifies which parameter of an annotated method should be treated as format-string</param>
  public StringFormatMethodAttribute(string formatParameterName) {
    myFormatParameterName = formatParameterName;
  }

  /// <summary>
  /// Gets format parameter name
  /// IDE 据此定位格式串参数，无需在运行时使用。
  /// </summary>
  public string FormatParameterName => myFormatParameterName;
}

/// <summary>
/// Indicates that the function argument should be string literal and match one  of the parameters of the caller function.
/// For example, <see cref="ArgumentNullException"/> has such parameter.
/// IDE 静态分析用：标明参数必须传入调用方某个参数的名称字符串，便于重构时同步更新。
/// </summary>
[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
internal sealed class InvokerParameterNameAttribute : Attribute { }

/// <summary>
/// Indicates that the marked method is assertion method, i.e. it halts control flow if one of the conditions is satisfied. 
/// To set the condition, mark one of the parameters with <see cref="AssertionConditionAttribute"/> attribute
/// IDE 静态分析用：标明该方法满足条件时会中断控制流，用于辅助空值检查等数据流推断。
/// </summary>
/// <seealso cref="AssertionConditionAttribute"/>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
internal sealed class AssertionMethodAttribute : Attribute { }

/// <summary>
/// Indicates the condition parameter of the assertion method. 
/// The method itself should be marked by <see cref="AssertionMethodAttribute"/> attribute.
/// The mandatory argument of the attribute is the assertion type.
/// IDE 静态分析用：标明断言方法中哪个参数承载判断条件及其成立方式。
/// </summary>
/// <seealso cref="AssertionConditionType"/>
[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
internal sealed class AssertionConditionAttribute : Attribute {
  private readonly AssertionConditionType myConditionType;

  /// <summary>
  /// Initializes new instance of AssertionConditionAttribute
  /// </summary>
  /// <param name="conditionType">Specifies condition type</param>
  public AssertionConditionAttribute(AssertionConditionType conditionType) {
    myConditionType = conditionType;
  }

  /// <summary>
  /// Gets condition type
  /// IDE 据此判断断言成立后控制流如何继续。
  /// </summary>
  public AssertionConditionType ConditionType => myConditionType;
}

/// <summary>
/// Specifies assertion type. If the assertion method argument satisifes the condition, then the execution continues. 
/// Otherwise, execution is assumed to be halted
/// 供 IDE 判断断言条件成立的方向，纯静态分析标记，不参与运行时逻辑。
/// </summary>
internal enum AssertionConditionType {
  /// <summary>
  /// Indicates that the marked parameter should be evaluated to true
  /// 条件为真时继续执行。
  /// </summary>
  IS_TRUE = 0,

  /// <summary>
  /// Indicates that the marked parameter should be evaluated to false
  /// 条件为假时继续执行。
  /// </summary>
  IS_FALSE = 1,

  /// <summary>
  /// Indicates that the marked parameter should be evaluated to null value
  /// 参数为空时继续执行。
  /// </summary>
  IS_NULL = 2,

  /// <summary>
  /// Indicates that the marked parameter should be evaluated to not null value
  /// 参数非空时继续执行，常用于空值检查断言。
  /// </summary>
  IS_NOT_NULL = 3
}

/// <summary>
/// Indicates that the marked method unconditionally terminates control flow execution.
/// For example, it could unconditionally throw exception
/// IDE 静态分析用：标明方法必定终止流程，其后的代码视为不可达。
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
internal sealed class TerminatesProgramAttribute : Attribute { }

/// <summary>
/// Indicates that the value of marked element could be <c>null</c> sometimes, so the check for <c>null</c> is necessary before its usage
/// IDE 静态分析用：提示返回值或参数可能为 null，使用前应判空，避免脚本绑定处空引用。
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.Delegate | AttributeTargets.Field, AllowMultiple = false,
  Inherited = true)]
internal sealed class CanBeNullAttribute : Attribute { }

/// <summary>
/// Indicates that the value of marked element could never be <c>null</c>
/// IDE 静态分析用：承诺该元素永不为 null，可省略冗余判空。
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.Delegate | AttributeTargets.Field, AllowMultiple = false,
  Inherited = true)]
internal sealed class NotNullAttribute : Attribute { }

/// <summary>
/// Indicates that the value of marked type (or its derivatives) cannot be compared using '==' or '!=' operators.
/// There is only exception to compare with <c>null</c>, it is permitted
/// IDE 静态分析用：禁止对类型使用 ==/!= 比较，仅允许与 null 比较，提示改用 Equals 语义。
/// </summary>
[AttributeUsage(AttributeTargets.Interface | AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = true)]
internal sealed class CannotApplyEqualityOperatorAttribute : Attribute { }

/// <summary>
/// When applied to target attribute, specifies a requirement for any type which is marked with 
/// target attribute to implement or inherit specific type or types
/// IDE 静态分析用：声明被标注的特性要求其宿主类型必须继承指定的基类或接口。
/// </summary>
/// <example>
/// <code>
/// [BaseTypeRequired(typeof(IComponent)] // Specify requirement
/// public class ComponentAttribute : Attribute 
/// {}
/// 
/// [Component] // ComponentAttribute requires implementing IComponent interface
/// public class MyComponent : IComponent
/// {}
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
[BaseTypeRequired(typeof(Attribute))]
internal sealed class BaseTypeRequiredAttribute : Attribute {
  private readonly Type[] myBaseTypes;

  /// <summary>
  /// Initializes new instance of BaseTypeRequiredAttribute
  /// </summary>
  /// <param name="baseType">Specifies which types are required</param>
  public BaseTypeRequiredAttribute(Type baseType) {
    myBaseTypes = new[] { baseType };
  }

  /// <summary>
  /// Gets enumerations of specified base types
  /// IDE 检查类型约束时读取该集合，运行时不使用。
  /// </summary>
  public IEnumerable<Type> BaseTypes => myBaseTypes;
}

/// <summary>
/// Indicates that the marked symbol is used implicitly (e.g. via reflection, in external library),
/// so this symbol will not be marked as unused (as well as by other usage inspections)
/// IDE 静态分析用：标明符号通过反射或外部库间接使用，抑制静态检查的未使用提示。
/// </summary>
[AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
internal sealed class UsedImplicitlyAttribute : Attribute {
  [UsedImplicitly]
  public UsedImplicitlyAttribute()
    : this(ImplicitUseKindFlags.Default, ImplicitUseTargetFlags.Default) { }

  [UsedImplicitly]
  public UsedImplicitlyAttribute(ImplicitUseKindFlags useKindFlags, ImplicitUseTargetFlags targetFlags) {
    UseKindFlags = useKindFlags;
    TargetFlags = targetFlags;
  }

  [UsedImplicitly]
  public UsedImplicitlyAttribute(ImplicitUseKindFlags useKindFlags)
    : this(useKindFlags, ImplicitUseTargetFlags.Default) { }

  [UsedImplicitly]
  public UsedImplicitlyAttribute(ImplicitUseTargetFlags targetFlags)
    : this(ImplicitUseKindFlags.Default, targetFlags) { }

  /// <summary>
  /// 隐式使用的方式标志，决定访问、赋值或实例化是否被视作有效使用。
  /// </summary>
  [UsedImplicitly]
  public ImplicitUseKindFlags UseKindFlags { get; private set; }

  /// <summary>
  /// Gets value indicating what is meant to be used
  /// </summary>
  [UsedImplicitly]
  public ImplicitUseTargetFlags TargetFlags { get; private set; }
}

/// <summary>
/// Should be used on attributes and causes ReSharper to not mark symbols marked with such attributes as unused (as well as by other usage inspections)
/// IDE 静态分析用：标注在自定义特性上，使被该特性标记的符号不报未使用。
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
internal sealed class MeansImplicitUseAttribute : Attribute {
  [UsedImplicitly]
  public MeansImplicitUseAttribute()
    : this(ImplicitUseKindFlags.Default, ImplicitUseTargetFlags.Default) { }

  [UsedImplicitly]
  public MeansImplicitUseAttribute(ImplicitUseKindFlags useKindFlags, ImplicitUseTargetFlags targetFlags) {
    UseKindFlags = useKindFlags;
    TargetFlags = targetFlags;
  }

  [UsedImplicitly]
  public MeansImplicitUseAttribute(ImplicitUseKindFlags useKindFlags)
    : this(useKindFlags, ImplicitUseTargetFlags.Default) { }

  [UsedImplicitly]
  public MeansImplicitUseAttribute(ImplicitUseTargetFlags targetFlags)
    : this(ImplicitUseKindFlags.Default, targetFlags) { }

  /// <summary>
  /// 隐式使用的方式标志，决定访问、赋值或实例化是否被视作有效使用。
  /// </summary>
  [UsedImplicitly]
  public ImplicitUseKindFlags UseKindFlags { get; private set; }

  /// <summary>
  /// Gets value indicating what is meant to be used
  /// </summary>
  [UsedImplicitly]
  public ImplicitUseTargetFlags TargetFlags { get; private set; }
}

/// <summary>
/// 指定“隐式使用”的具体方式，供 IDE 判断哪些成员不应被标记为未使用。
/// </summary>
[Flags]
internal enum ImplicitUseKindFlags {
  Default = Access | Assign | InstantiatedWithFixedConstructorSignature,

  /// <summary>
  /// Only entity marked with attribute considered used
  /// </summary>
  Access = 1,

  /// <summary>
  /// Indicates implicit assignment to a member
  /// </summary>
  Assign = 2,

  /// <summary>
  /// Indicates implicit instantiation of a type with fixed constructor signature.
  /// That means any unused constructor parameters won't be reported as such.
  /// </summary>
  InstantiatedWithFixedConstructorSignature = 4,

  /// <summary>
  /// Indicates implicit instantiation of a type
  /// </summary>
  InstantiatedNoFixedConstructorSignature = 8
}

/// <summary>
/// Specify what is considered used implicitly when marked with <see cref="MeansImplicitUseAttribute"/> or <see cref="UsedImplicitlyAttribute"/>
/// 指定隐式使用标记的作用范围：仅自身，还是连同成员一起视为已使用。
/// </summary>
[Flags]
internal enum ImplicitUseTargetFlags {
  Default = Itself,

  Itself = 1,

  /// <summary>
  /// Members of entity marked with attribute are considered used
  /// </summary>
  Members = 2,

  /// <summary>
  /// Entity marked with attribute and all its members considered used
  /// </summary>
  WithMembers = Itself | Members
}

/// <summary>
/// This attribute is intended to mark publicly available API which should not be removed and so is treated as used.
/// IDE 静态分析用：标明是对外公开 API，禁止被自动清理或误报未使用。
/// </summary>
[MeansImplicitUse]
internal sealed class PublicAPIAttribute : Attribute {
  public PublicAPIAttribute() { }

  // ReSharper disable UnusedParameter.Local
  public PublicAPIAttribute(string comment)
    // ReSharper restore UnusedParameter.Local
  { }
}

/// <summary>
/// Tells code analysis engine if the parameter is completely handled when the invoked method is on stack. 
/// If the parameter is delegate, indicates that delegate is executed while the method is executed.
/// If the parameter is enumerable, indicates that it is enumerated while the method is executed.
/// IDE 静态分析用：标明参数在方法调用期间即被消费，调用后无需保持其存活。
/// </summary>
[AttributeUsage(AttributeTargets.Parameter, Inherited = true)]
internal sealed class InstantHandleAttribute : Attribute { }

/// <summary>
/// Indicates that method doesn't contain observable side effects.
/// The same as <see cref="System.Diagnostics.Contracts.PureAttribute"/>
/// IDE 静态分析用：标明方法无可见副作用，可在优化或分析时安全重排。
/// </summary>
[AttributeUsage(AttributeTargets.Method, Inherited = true)]
internal sealed class PureAttribute : Attribute { }
