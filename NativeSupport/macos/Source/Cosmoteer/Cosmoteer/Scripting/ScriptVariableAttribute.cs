using System;

namespace Cosmoteer.Scripting;

/// <summary>
/// Marks a property, field, or method of a script context type as a top-level variable or function that can be accessed by rules scripts.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true)]
public sealed class ScriptVariableAttribute : Attribute
{
	/// <summary>
	/// Gets the name by which scripts refer to the variable or function.
	/// </summary>
	public string Name { get; }

	/// <summary>
	/// Creates a new ScriptVariableAttribute with the specified script name.
	/// </summary>
	public ScriptVariableAttribute(string name)
	{
		Name = name;
	}
}
