using System;
using System.Reflection;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Scripting;

/// <summary>
/// A rules script expression that is evaluated against a context object and returns a result.
/// See <see cref="T:Cosmoteer.Scripting.ScriptCompiler" /> for the supported syntax.
/// </summary>
/// <typeparam name="TContext">The type that defines the variables and functions accessible to the script.</typeparam>
/// <typeparam name="TResult">The type of value returned by the script.</typeparam>
public sealed class ScriptFunc<TContext, TResult>
{
	private readonly Func<TContext, TResult> _func;

	/// <summary>
	/// Gets the source code of this script.
	/// </summary>
	public string Source { get; }

	/// <summary>
	/// Compiles a new ScriptFunc from the specified source code.
	/// </summary>
	/// <exception cref="T:Cosmoteer.Scripting.ScriptException">The source code is invalid.</exception>
	public ScriptFunc(string source)
	{
		Source = source;
		_func = ScriptCompiler.CompileFunc<TContext, TResult>(source);
	}

	/// <summary>
	/// Reads and compiles a ScriptFunc from the specified reader.
	/// </summary>
	[GenericConstructor]
	private ScriptFunc(GenericSerialReader reader, MemberInfo member)
		: this(reader.Read<string>(ReadFlags.None, null, member))
	{
	}

	/// <summary>
	/// Executes this script using the specified context and returns the result.
	/// </summary>
	/// <exception cref="T:Cosmoteer.Scripting.ScriptException">The script threw an exception.</exception>
	public TResult Invoke(TContext context)
	{
		try
		{
			return _func(context);
		}
		catch (Exception ex)
		{
			throw new ScriptException("Error while executing script \"" + Source + "\": " + ex.Message, ex);
		}
	}

	/// <summary>
	/// Returns the source code of this script.
	/// </summary>
	public override string ToString()
	{
		return Source;
	}
}
