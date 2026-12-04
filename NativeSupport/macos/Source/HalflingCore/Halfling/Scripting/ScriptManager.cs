using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using Halfling.IO;
using Halfling.Logging;
using IronPython.Hosting;
using Microsoft.Scripting;
using Microsoft.Scripting.Hosting;

namespace Halfling.Scripting;

/// <summary>
/// Loads, manages, and executes scripts in various languages.
/// </summary>
public class ScriptManager
{
	/// <summary>
	/// Releases a temporary ScriptScope when disposed.
	/// </summary>
	public struct ScriptScopeReleaser : IDisposable
	{
		private ScriptManager? _sm;

		private ScriptScope? _scope;

		/// <summary>
		/// Creates a ScriptScopeReleaser that releases the specified ScriptScope when disposed.
		/// </summary>
		public ScriptScopeReleaser(ScriptManager sm, ScriptScope scope)
		{
			if (sm == null)
			{
				throw new ArgumentNullException("sm");
			}
			if (scope == null)
			{
				throw new ArgumentNullException("scope");
			}
			_sm = sm;
			_scope = scope;
		}

		/// <summary>
		/// Releases the ScriptScope to be reused later. This will clear all of its variables.
		/// </summary>
		public void Dispose()
		{
			if (_sm == null || _scope == null)
			{
				throw new ObjectDisposedException("ScriptScopeReleaser");
			}
			foreach (string name in _scope.GetVariableNames())
			{
				if (name != "__builtins__")
				{
					_scope.RemoveVariable(name);
				}
			}
			ConcurrentStack<ScriptScope> stack = _sm._cachedScriptScopes.GetOrAdd(_scope.Engine, (ScriptEngine _) => new ConcurrentStack<ScriptScope>());
			stack.Push(_scope);
			_sm = null;
			_scope = null;
		}
	}

	private readonly Dictionary<ScriptLanguage, ScriptEngine> _enginesByLanguage = new Dictionary<ScriptLanguage, ScriptEngine>();

	private readonly Dictionary<ScriptEngine, ScriptLanguage> _languagesByEngine = new Dictionary<ScriptEngine, ScriptLanguage>();

	private readonly Dictionary<(ScriptLanguage Language, AbsolutePath Path), CompiledCode> _loadedScripts = new Dictionary<(ScriptLanguage, AbsolutePath), CompiledCode>();

	private readonly ConcurrentDictionary<ScriptEngine, ConcurrentStack<ScriptScope>> _cachedScriptScopes = new ConcurrentDictionary<ScriptEngine, ConcurrentStack<ScriptScope>>();

	/// <summary>
	/// Gets or sets the default language to use when no language is specified.
	/// </summary>
	public ScriptLanguage DefaultLanguage { get; set; }

	/// <summary>
	/// Gets the initial variables that will be set for all *newly-created* scopes.
	/// </summary>
	public Dictionary<string, object?> GlobalVariables { get; } = new Dictionary<string, object>();

	/// <summary>
	/// Returns the ScriptEngine for the specified language, creating it if necessary.
	/// </summary>
	public ScriptEngine GetScriptEngine(ScriptLanguage language)
	{
		lock (_enginesByLanguage)
		{
			if (!_enginesByLanguage.TryGetValue(language, out ScriptEngine ret))
			{
				if (language != ScriptLanguage.Python)
				{
					throw new NotSupportedException($"Unknown ScriptLanguage '{language}'.");
				}
				CultureInfo culture = CultureInfo.CurrentCulture;
				CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
				ret = Python.CreateEngine();
				CultureInfo.CurrentCulture = culture;
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				foreach (Assembly a in assemblies)
				{
					ret.Runtime.LoadAssembly(a);
				}
				ret.Runtime.IO.SetOutput(Stream.Null, Logger.CreateLogInputWriter(LogTypes.ScriptOutput));
				ret.Runtime.IO.SetErrorOutput(Stream.Null, Logger.CreateLogInputWriter(LogTypes.ScriptOutputError));
				_enginesByLanguage.Add(language, ret);
				lock (_languagesByEngine)
				{
					_languagesByEngine.Add(ret, language);
				}
			}
			return ret;
		}
	}

	/// <summary>
	/// Returns the ScriptEngine for the default language, creating it if necessary.
	/// </summary>
	public ScriptEngine GetScriptEngine()
	{
		return GetScriptEngine(DefaultLanguage);
	}

	/// <summary>
	/// Returns the scripting languages used by the specified ScriptEngine.
	/// </summary>
	public ScriptLanguage GetLanguageForEngine(ScriptEngine engine)
	{
		if (engine == null)
		{
			throw new ArgumentNullException("engine");
		}
		lock (_languagesByEngine)
		{
			return _languagesByEngine[engine];
		}
	}

	/// <summary>
	/// Returns the scripting language used by the specified CompiledCode.
	/// </summary>
	public ScriptLanguage GetLanguageForScript(CompiledCode script)
	{
		if (script == null)
		{
			throw new ArgumentNullException("script");
		}
		return GetLanguageForEngine(script.Engine);
	}

	/// <summary>
	/// Creates a new ScriptScope of the specified language and initialized with the GlobalVariables property.
	/// </summary>
	public ScriptScope CreateScope(ScriptLanguage language)
	{
		ScriptEngine engine = GetScriptEngine(language);
		ScriptScope scope = engine.CreateScope();
		foreach (var (key, value) in GlobalVariables)
		{
			scope.SetVariable(key, value);
		}
		return scope;
	}

	/// <summary>
	/// Creates a new ScriptScope of the default language and initialized with the GlobalVariables property.
	/// </summary>
	public ScriptScope CreateScope()
	{
		return CreateScope(DefaultLanguage);
	}

	/// <summary>
	/// Creates a new ScriptScope that can be used to execute the specified CompiledCode and initialized with the GlobalVariables property.
	/// </summary>
	public ScriptScope CreateScope(CompiledCode script)
	{
		return CreateScope(GetLanguageForScript(script));
	}

	/// <summary>
	/// Creates a new ScriptScope of the specified language and initialized with the GlobalVariables property.
	/// Disposing the returned object will release the created ScriptScope for later reuse.
	/// </summary>
	public ScriptScopeReleaser CreateTempScope(ScriptLanguage language, out ScriptScope scope)
	{
		ScriptEngine engine = GetScriptEngine(language);
		if (!_cachedScriptScopes.TryGetValue(engine, out ConcurrentStack<ScriptScope> stack) || !stack.TryPop(out scope))
		{
			scope = CreateScope(language);
		}
		else
		{
			foreach (var (key, value) in GlobalVariables)
			{
				scope.SetVariable(key, value);
			}
		}
		return new ScriptScopeReleaser(this, scope);
	}

	/// <summary>
	/// Creates a new ScriptScope of the default language and initialized with the GlobalVariables property.
	/// Disposing the returned object will release the created ScriptScope for later reuse.
	/// </summary>
	public ScriptScopeReleaser CreateTempScope(out ScriptScope scope)
	{
		return CreateTempScope(DefaultLanguage, out scope);
	}

	/// <summary>
	/// Creates a new ScriptScope that can be used to execute the specified CompiledCode and initialized with the GlobalVariables property.
	/// Disposing the returned object will release the created ScriptScope for later reuse.
	/// </summary>
	public ScriptScopeReleaser CreateTempScope(CompiledCode script, out ScriptScope scope)
	{
		return CreateTempScope(GetLanguageForScript(script), out scope);
	}

	/// <summary>
	/// Returns a new CompiledCode by parsing the specified string as the specified language.
	/// The CompiledCode can be executed in conjunction with a ScriptScope.
	/// </summary>
	public CompiledCode CreateScriptFromString(string script, ScriptLanguage language, SourceCodeKind kind = SourceCodeKind.SingleStatement)
	{
		ScriptEngine engine = GetScriptEngine(language);
		return engine.CreateScriptSourceFromString(script, kind).Compile();
	}

	/// <summary>
	/// Returns a new CompiledCode by parsing the specified string as the default language.
	/// The CompiledCode can be executed in conjunction with a ScriptScope.
	/// </summary>
	public CompiledCode CreateScriptFromString(string script, SourceCodeKind kind = SourceCodeKind.SingleStatement)
	{
		return CreateScriptFromString(script, DefaultLanguage, kind);
	}

	/// <summary>
	/// Returns a new CompiledCode loaded from the file at the specified path and parsing it as the specified language.
	/// </summary>
	/// <param name="cache">
	/// If true, the returned CompiledCode will be cached so that it can be re-used by other calls to LoadScriptFromFile that also specify this parameter.
	/// </param>
	public CompiledCode LoadScriptFromFile(string filepath, ScriptLanguage language, bool cache = true)
	{
		ScriptEngine engine = GetScriptEngine(language);
		if (cache)
		{
			lock (_loadedScripts)
			{
				(ScriptLanguage, AbsolutePath) key = (language, (AbsolutePath?)filepath);
				if (!_loadedScripts.TryGetValue(key, out CompiledCode ret))
				{
					string script = File.ReadAllText(filepath);
					ret = CreateScriptFromString(script, language, SourceCodeKind.File);
					_loadedScripts.Add(key, ret);
				}
				return ret;
			}
		}
		return engine.CreateScriptSourceFromFile(filepath).Compile();
	}

	/// <summary>
	/// Returns a new CompiledCode loaded from the file at the specified path, auto-detecting the language from its filename.
	/// </summary>
	/// <param name="cache">
	/// If true, the loaded script will be cached so that it can be re-used by other calls to LoadScriptFromFile and ExecuteFile that also specify this parameter.
	/// </param>
	public CompiledCode LoadScriptFromFile(string filepath, out ScriptLanguage language, bool cache = true)
	{
		language = DetectLanguageFromFilename(filepath);
		return LoadScriptFromFile(filepath, language, cache);
	}

	/// <summary>
	/// Returns a new CompiledCode loaded from the file at the specified path, auto-detecting the language from its filename.
	/// </summary>
	/// <param name="cache">
	/// If true, the loaded script will be cached so that it can be re-used by other calls to LoadScriptFromFile and ExecuteFile that also specify this parameter.
	/// </param>
	public CompiledCode LoadScriptFromFile(string filepath, bool cache = true)
	{
		ScriptLanguage language = DetectLanguageFromFilename(filepath);
		return LoadScriptFromFile(filepath, language, cache);
	}

	/// <summary>
	/// Executes the specified script using the specified scope.
	/// </summary>
	/// <returns>The value returned by the executed script.</returns>
	public dynamic ExecuteScript(CompiledCode script, ScriptScope scope)
	{
		if (script == null)
		{
			throw new ArgumentNullException("script");
		}
		if (scope == null)
		{
			throw new ArgumentNullException("scope");
		}
		return script.Execute(scope);
	}

	/// <summary>
	/// Executes the specified script using a new one-time-use scope.
	/// </summary>
	/// <returns>The value returned by the executed script.</returns>
	public dynamic ExecuteScript(CompiledCode script)
	{
		ScriptScope scope;
		using (CreateTempScope(GetLanguageForScript(script), out scope))
		{
			return ExecuteScript(script, scope);
		}
	}

	/// <summary>
	/// Executes the specified string using the specified scope.
	/// </summary>
	/// <returns>The value returned by the executed script.</returns>
	public dynamic ExecuteString(string script, ScriptScope scriptScope, SourceCodeKind kind = SourceCodeKind.SingleStatement)
	{
		ScriptEngine engine = GetScriptEngine(GetLanguageForEngine(scriptScope.Engine));
		ScriptSource scriptSource = engine.CreateScriptSourceFromString(script, SourceCodeKind.SingleStatement);
		return scriptSource.Execute(scriptScope);
	}

	/// <summary>
	/// Executes the specified string parsed as the specified language, using a new one-time-use scope.
	/// </summary>
	/// <returns>The value returned by the executed script.</returns>
	public dynamic ExecuteString(string script, ScriptLanguage language, SourceCodeKind kind = SourceCodeKind.SingleStatement)
	{
		ScriptEngine engine = GetScriptEngine(language);
		ScriptSource scriptSource = engine.CreateScriptSourceFromString(script, SourceCodeKind.SingleStatement);
		ScriptScope scope;
		using (CreateTempScope(language, out scope))
		{
			return scriptSource.Execute(scope);
		}
	}

	/// <summary>
	/// Executes the specified string parsed as the default language, using a new one-time-use scope.
	/// </summary>
	/// <returns>The value returned by the executed script.</returns>
	public dynamic ExecuteString(string script, SourceCodeKind kind = SourceCodeKind.SingleStatement)
	{
		return ExecuteString(script, DefaultLanguage, kind);
	}

	/// <summary>
	/// Executes the specified script file by parsing it as the specified language and using the specified scope.
	/// </summary>
	/// <param name="cache">
	/// If true, the loaded script will be cached so that it can be re-used by other calls to LoadScriptFromFile and ExecuteFile that also specify this parameter.
	/// </param>
	/// <returns>The value returned by the executed script.</returns>
	public dynamic ExecuteFile(string filepath, ScriptLanguage language, ScriptScope scope, bool cache = true)
	{
		CompiledCode script = LoadScriptFromFile(filepath, language, cache);
		return ExecuteScript(script, scope);
	}

	/// <summary>
	/// Executes the specified script file using the specified scope. The language will be auto-detected from the script's filename.
	/// </summary>
	/// <param name="cache">
	/// If true, the loaded script will be cached so that it can be re-used by other calls to LoadScriptFromFile and ExecuteFile that also specify this parameter.
	/// </param>
	/// <returns>The value returned by the executed script.</returns>
	public dynamic ExecuteFile(string filepath, ScriptScope scope, bool cache = true)
	{
		CompiledCode script = LoadScriptFromFile(filepath, cache);
		return ExecuteScript(script, scope);
	}

	/// <summary>
	/// Executes the specified script file by parsing it as the specified language and using a new one-time-use scope.
	/// </summary>
	/// <param name="cache">
	/// If true, the loaded script will be cached so that it can be re-used by other calls to LoadScriptFromFile and ExecuteFile that also specify this parameter.
	/// </param>
	/// <returns>The value returned by the executed script.</returns>
	public dynamic ExecuteFile(string filepath, ScriptLanguage language, bool cache = true)
	{
		CompiledCode script = LoadScriptFromFile(filepath, language, cache);
		ScriptScope scope;
		using (CreateTempScope(language, out scope))
		{
			return ExecuteScript(script, scope);
		}
	}

	/// <summary>
	/// Executes the specified script file using a new one-time-use scope. The language will be auto-detected from the script's filename.
	/// </summary>
	/// <param name="cache">
	/// If true, the loaded script will be cached so that it can be re-used by other calls to LoadScriptFromFile and ExecuteFile that also specify this parameter.
	/// </param>
	/// <returns>The value returned by the executed script.</returns>
	public dynamic ExecuteFile(string filepath, bool cache = true)
	{
		CompiledCode script = LoadScriptFromFile(filepath, out var language, cache);
		ScriptScope scope;
		using (CreateTempScope(language, out scope))
		{
			return ExecuteScript(script, scope);
		}
	}

	/// <summary>
	/// Given the specified file filepath, returns the ScriptLanguage used to execute the specified file.
	/// </summary>
	public static ScriptLanguage DetectLanguageFromFilename(string filepath)
	{
		if (filepath == null)
		{
			throw new ArgumentNullException("filepath");
		}
		string ext = Path.GetExtension(filepath).ToLowerInvariant();
		if (ext == ".py" || ext == ".pyc")
		{
			return ScriptLanguage.Python;
		}
		throw new NotSupportedException("Could not detect script language from file extension '" + ext + "'.");
	}
}
