using System;
using System.Reflection;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Scripting;

/// <summary>
/// A rules script statement that is executed against a context object for its side effects.
/// See <see cref="T:Cosmoteer.Scripting.ScriptCompiler" /> for the supported syntax.
/// </summary>
/// <typeparam name="TContext">The type that defines the variables and functions accessible to the script.</typeparam>
public sealed class ScriptAction<TContext>
{
	private readonly Action<TContext> _action;

	/// <summary>
	/// Gets the source code of this script.
	/// </summary>
	public string Source { get; }

	/// <summary>
	/// Compiles a new ScriptAction from the specified source code.
	/// </summary>
	/// <exception cref="T:Cosmoteer.Scripting.ScriptException">The source code is invalid.</exception>
	public ScriptAction(string source)
	{
		Source = source;
		_action = ScriptCompiler.CompileAction<TContext>(source);
	}

	/// <summary>
	/// Reads and compiles a ScriptAction from the specified reader.
	/// </summary>
	[GenericConstructor]
	private ScriptAction(GenericSerialReader reader, MemberInfo member)
		: this(reader.Read<string>(ReadFlags.None, null, member))
	{
	}

	/// <summary>
	/// Executes this script using the specified context.
	/// </summary>
	/// <exception cref="T:Cosmoteer.Scripting.ScriptException">The script threw an exception.</exception>
	public void Invoke(TContext context)
	{
		try
		{
			_action(context);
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
