using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Halfling.Gui.Components.DataBinding;
using Halfling.IO;
using Halfling.Platforms;

namespace Halfling.Logging;

/// <summary>
/// Handles various logging operations such as redirecting streams and keeping a log history.
/// </summary>
public static class Logger
{
	/// <summary>
	/// A TextWriter that receives log input and forwards it to all the output writers while keeping a historical record of the log text.
	/// </summary>
	private class LogInputWriter : TextWriter
	{
		private readonly LogTypes _logType;

		private readonly StringBuilder _sb = new StringBuilder();

		// The original Unix console stream also takes Console.Out's monitor. Take it
		// first so intercepted Console.WriteLine and direct Logger calls agree on lock order.

		/// <summary>
		/// Not supported.
		/// </summary>
		public override Encoding Encoding => System.Text.Encoding.Default;

		/// <summary>
		/// Creates a new LogInputWriter that writes to the specified log types.
		/// </summary>
		public LogInputWriter(LogTypes logType)
		{
			_logType = logType;
		}

		/// <summary>
		/// Flushes the accumulated text to all of the output writers.
		/// </summary>
		public override void Flush() => Flush(recordInHistory: true);

		private void Flush(bool recordInHistory)
		{
			lock (Console.Out)
			{
				if (_sb.Length <= 0)
				{
					return;
				}
				if (CensorUserFolder)
				{
					CensorUserFolderIn(_sb);
				}
				string str = DateTime.Now.ToString(CultureInfo.InvariantCulture) + "  |  " + _sb;
				_sb.Clear();
				foreach (var (w, logTypes2) in s_outputWriters)
				{
					if ((logTypes2 & _logType) != 0)
					{
						w.Write(str);
						w.Flush();
					}
				}
				if (recordInHistory)
				{
					s_addToHistory(str, _logType);
				}
			}
		}

		public override void WriteLine(string? value)
		{
			lock (Console.Out)
			{
				base.WriteLine(value);
			}
		}

		internal void WriteOutputOnlyLine(string value)
		{
			lock (Console.Out)
			{
				_sb.AppendLine(value);
				Flush(recordInHistory: false);
			}
		}

		/// <summary>
		/// Writes the specified character to the text buffer. Will not cause the accumulated text to be forwarded to the output
		/// writers until either Flush() is called or a newline '\n' character is written.
		/// </summary>
		public override void Write(char value)
		{
			lock (Console.Out)
			{
				_sb.Append(value);
				if (value == '\n')
				{
					Flush();
				}
			}
		}
	}

	/// <summary>
	/// Stores a limited amount of log history.
	/// </summary>
	public class LogHistory : IList<LogEntry>, ICollection<LogEntry>, IEnumerable<LogEntry>, IEnumerable, IDataSource<LogEntry>
	{
		private readonly List<LogEntry> _logs = new List<LogEntry>();

		private EventHandler<DataRangeEventArgs>? e_dataRangeAdding;

		private EventHandler<DataRangeEventArgs>? e_dataRangeAdded;

		private EventHandler<DataRangeEventArgs>? e_dataRangeRemoving;

		private EventHandler<DataRangeEventArgs>? e_dataRangeRemoved;

		/// <summary>
		/// Gets or sets the maximum number of log entries to keep before discarding the oldest. The default is 1000.
		/// </summary>
		public int MaxLogEntries
		{
			get;
			set
			{
				if (value < 1)
				{
					throw new ArgumentOutOfRangeException("value");
				}
				field = value;
				CullOldestLogEntries(0);
			}
		} = 10000;

		/// <summary>
		/// Gets the number of recorded log entries. This may be less than the total number of logs made because old log entries may be forgotten.
		/// </summary>
		public int Count => _logs.Count;

		/// <summary>
		/// Gets the log entry at the specified index.
		/// </summary>
		public LogEntry this[int index] => _logs[index];

		/// <summary>
		/// Gets a value indicating whether the <see cref="T:System.Collections.Generic.ICollection`1" /> is read-only.
		/// </summary>
		bool ICollection<LogEntry>.IsReadOnly => true;

		/// <summary>
		/// Gets or sets the synchronization context on which log history updates will be run, or null to update the log history on the thread doing the logging, which is potentially unsafe.
		/// </summary>
		public SynchronizationContext? SynchronizationContext { get; set; }

		LogEntry IList<LogEntry>.this[int index]
		{
			get
			{
				return _logs[index];
			}
			set
			{
				throw new NotSupportedException();
			}
		}

		/// <summary>
		/// Invoked just before a range of data elements is about to be added to the collection.
		/// </summary>
		event EventHandler<DataRangeEventArgs> IDataSource<LogEntry>.DataRangeAdding
		{
			add
			{
				e_dataRangeAdding = (EventHandler<DataRangeEventArgs>)Delegate.Combine(e_dataRangeAdding, value);
			}
			remove
			{
				e_dataRangeAdding = (EventHandler<DataRangeEventArgs>)Delegate.Remove(e_dataRangeAdding, value);
			}
		}

		/// <summary>
		/// Invoked when a range of data elements has been added to the collection.
		/// </summary>
		event EventHandler<DataRangeEventArgs> IDataSource<LogEntry>.DataRangeAdded
		{
			add
			{
				e_dataRangeAdded = (EventHandler<DataRangeEventArgs>)Delegate.Combine(e_dataRangeAdded, value);
			}
			remove
			{
				e_dataRangeAdded = (EventHandler<DataRangeEventArgs>)Delegate.Remove(e_dataRangeAdded, value);
			}
		}

		/// <summary>
		/// Invoked when a range of data elements is about to be updated.
		/// </summary>
		event EventHandler<DataRangeEventArgs> IDataSource<LogEntry>.DataRangeUpdating
		{
			add
			{
			}
			remove
			{
			}
		}

		/// <summary>
		/// Invoked when a range of data elements have been updates.
		/// </summary>
		event EventHandler<DataRangeEventArgs> IDataSource<LogEntry>.DataRangeUpdated
		{
			add
			{
			}
			remove
			{
			}
		}

		/// <summary>
		/// Invoked when a range of data elements is about to be removed from the collection.
		/// </summary>
		event EventHandler<DataRangeEventArgs> IDataSource<LogEntry>.DataRangeRemoving
		{
			add
			{
				e_dataRangeRemoving = (EventHandler<DataRangeEventArgs>)Delegate.Combine(e_dataRangeRemoving, value);
			}
			remove
			{
				e_dataRangeRemoving = (EventHandler<DataRangeEventArgs>)Delegate.Remove(e_dataRangeRemoving, value);
			}
		}

		/// <summary>
		/// Invoked when a range of data elements have been removed.
		/// </summary>
		event EventHandler<DataRangeEventArgs> IDataSource<LogEntry>.DataRangeRemoved
		{
			add
			{
				e_dataRangeRemoved = (EventHandler<DataRangeEventArgs>)Delegate.Combine(e_dataRangeRemoved, value);
			}
			remove
			{
				e_dataRangeRemoved = (EventHandler<DataRangeEventArgs>)Delegate.Remove(e_dataRangeRemoved, value);
			}
		}

		/// <summary>
		/// Creates the LogHistory object.
		/// </summary>
		/// <param name="addLogEntry">A method that can be used to add log entries to the history.</param>
		public LogHistory(out Action<string, LogTypes> addLogEntry)
		{
			addLogEntry = AddLogEntry;
		}

		/// <summary>
		/// Clears the entire log history.
		/// </summary>
		public void Clear()
		{
			int count = _logs.Count;
			e_dataRangeRemoving?.Invoke(this, new DataRangeEventArgs(0, count));
			_logs.Clear();
			e_dataRangeRemoved?.Invoke(this, new DataRangeEventArgs(0, count));
		}

		/// <summary>
		/// Returns an enumerator that iterates through all of the log entries in oldest-first order.
		/// </summary>
		public IEnumerator<LogEntry> GetEnumerator()
		{
			return _logs.GetEnumerator();
		}

		/// <summary>
		/// Returns an enumerator that iterates through all of the log entries in oldest-first order.
		/// </summary>
		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		/// <summary>
		/// Returns whether the specified LogEntry is contained within the recorded history of log entries.
		/// </summary>
		public bool Contains(LogEntry entry)
		{
			return _logs.Contains(entry);
		}

		/// <summary>
		/// Returns the index of the specified LogEntry, or -1 if the specified entry is not in the recorded history.
		/// </summary>
		public int IndexOf(LogEntry entry)
		{
			return _logs.IndexOf(entry);
		}

		/// <summary>
		/// Copies the contents of the log history into the specified array starting at the specified index.
		/// </summary>
		public void CopyTo(LogEntry[] array, int arrayIndex)
		{
			_logs.CopyTo(array, arrayIndex);
		}

		/// <summary>
		/// Returns the text of the entire recorded log history.
		/// </summary>
		public override string ToString()
		{
			StringBuilder sb = new StringBuilder();
			foreach (LogEntry log in _logs)
			{
				sb.Append(log.Text);
			}
			return sb.ToString();
		}

		void ICollection<LogEntry>.Add(LogEntry item)
		{
			throw new NotSupportedException();
		}

		void IList<LogEntry>.Insert(int index, LogEntry item)
		{
			throw new NotSupportedException();
		}

		bool ICollection<LogEntry>.Remove(LogEntry item)
		{
			throw new NotSupportedException();
		}

		void IList<LogEntry>.RemoveAt(int index)
		{
			throw new NotSupportedException();
		}

		/// <summary>
		/// Adds the specified log entry to the history, removing older entries as necessary.
		/// </summary>
		private void AddLogEntry(string text, LogTypes logType)
		{
			if (SynchronizationContext != null && (App.Director == null || Thread.CurrentThread != App.Director.MainThread))
			{
				SynchronizationContext.Post(_AddLogEntry, null);
			}
			else
			{
				_AddLogEntry(null);
			}
			void _AddLogEntry(object? state)
			{
				CullOldestLogEntries(1);
				e_dataRangeAdding?.Invoke(this, new DataRangeEventArgs(_logs.Count - 1, 1));
				_logs.Add(new LogEntry(text, logType));
				e_dataRangeAdded?.Invoke(this, new DataRangeEventArgs(_logs.Count - 1, 1));
			}
		}

		/// <summary>
		/// Removes enough of the oldest entries so that there are no more than MaxLogEntries in the history.
		/// </summary>
		/// <param name="willBeAdded">This number will be added to the existing number of log entries to determine how many should be removed.</param>
		private void CullOldestLogEntries(int willBeAdded)
		{
			int logCount = _logs.Count + willBeAdded;
			if (logCount > MaxLogEntries)
			{
				int toRemove = logCount - MaxLogEntries;
				e_dataRangeRemoving?.Invoke(this, new DataRangeEventArgs(0, toRemove));
				_logs.RemoveRange(0, toRemove);
				e_dataRangeRemoved?.Invoke(this, new DataRangeEventArgs(0, toRemove));
			}
		}
	}

	private static readonly ConcurrentDictionary<TextWriter, LogTypes> s_outputWriters;

	private static readonly LogInputWriter s_logWriter;

	private static readonly TextWriter s_logErrorWriter;

	private static readonly Action<string, LogTypes> s_addToHistory;

	private static TextWriter? s_originalConsoleOut;

	private static TextWriter? s_originalConsoleError;

	private static readonly string s_userHome;

	/// <summary>
	/// Gets a collection containing the most recent log entries.
	/// </summary>
	public static LogHistory History { get; }

	/// <summary>
	/// If true, censors the name of the user's personal folder.
	/// </summary>
	public static bool CensorUserFolder { get; }

	/// <summary>
	/// Initializes the Logger.
	/// </summary>
	static Logger()
	{
		s_outputWriters = new ConcurrentDictionary<TextWriter, LogTypes>();
		s_userHome = App.Platform.GetSpecialFolder(SpecialFolder.UserHome);
		CensorUserFolder = true;
		s_logWriter = new LogInputWriter(LogTypes.Standard);
		s_logErrorWriter = CreateLogInputWriter(LogTypes.Error);
		History = new LogHistory(out s_addToHistory);
	}

	/// <summary>
	/// Sets up this logger to receive console IO output and forward it to the output streams.
	/// Additionally, the stdout and stderr streams will be setup as output streams.
	/// </summary>
	public static void SetupConsoleInterception()
	{
		if (s_originalConsoleOut != null || s_originalConsoleError != null)
		{
			throw new InvalidOperationException("Console IO interception has already been setup.");
		}
		s_originalConsoleOut = Console.Out;
		s_originalConsoleError = Console.Error;
		RegisterLogOutputWriter(s_originalConsoleOut, LogTypes.Standard | LogTypes.ScriptInput | LogTypes.ScriptOutput, errorIfAlreadyRegistered: false);
		RegisterLogOutputWriter(s_originalConsoleError, LogTypes.Error | LogTypes.ScriptOutputError, errorIfAlreadyRegistered: false);
		Console.SetOut(CreateLogInputWriter(LogTypes.Standard));
		Console.SetError(CreateLogInputWriter(LogTypes.Error));
	}

	/// <summary>
	/// Cancels interception of console IO, restoring it to its default settings.
	/// </summary>
	public static void CancelConsoleInterception()
	{
		if (s_originalConsoleOut == null || s_originalConsoleError == null)
		{
			throw new InvalidOperationException("Console IO interception has not been setup.");
		}
		UnregisterLogOutputWriter(s_originalConsoleOut, errorIfNotRegistered: false);
		UnregisterLogOutputWriter(s_originalConsoleError, errorIfNotRegistered: false);
		Console.SetOut(s_originalConsoleOut);
		Console.SetError(s_originalConsoleError);
		s_originalConsoleOut = null;
		s_originalConsoleError = null;
	}

	/// <summary>
	/// Opens and returns new file to which log output will be written.
	/// </summary>
	public static StreamWriter SetupLogOutputFile(string filename)
	{
		Directory.CreateDirectory(new AbsolutePath(filename).Directory);
		StreamWriter ret = new StreamWriter(filename);
		RegisterLogOutputWriter(ret);
		return ret;
	}

	/// <summary>
	/// Adds the specified TextWriter to the list of writers that receive forwarded log output from the specified types.
	/// </summary>
	public static void RegisterLogOutputWriter(TextWriter writer, LogTypes logTypes = LogTypes.All, bool errorIfAlreadyRegistered = true)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		if (!s_outputWriters.TryAdd(writer, logTypes) & errorIfAlreadyRegistered)
		{
			throw new InvalidOperationException("The specified TextWriter was already registered.");
		}
	}

	/// <summary>
	/// Removes the specified TextWriter from the list of writers that received forwarded log output.
	/// </summary>
	public static void UnregisterLogOutputWriter(TextWriter writer, bool errorIfNotRegistered = true)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		if (!s_outputWriters.TryRemove(writer, out var _) & errorIfNotRegistered)
		{
			throw new InvalidOperationException("The specified TextWriter was not registered.");
		}
	}

	/// <summary>
	/// Returns a new TextWriter that, when written to, will record the output in the log history and forward the output to the output writer listening for the specified types.
	/// </summary>
	public static TextWriter CreateLogInputWriter(LogTypes logType)
	{
		return new LogInputWriter(logType);
	}

	/// <summary>
	/// Logs a line of text to the standard log output.
	/// </summary>
	public static void Log(string text)
	{
		s_logWriter.WriteLine(text);
	}

	/// <summary>
	/// Writes a diagnostic line to the standard log outputs without adding it to the interactive history.
	/// </summary>
	public static void LogOutputOnly(string text)
	{
		s_logWriter.WriteOutputOnlyLine(text);
	}

	/// <summary>
	/// Logs a line of text to the standard log output.
	/// </summary>
	public static void Log(string format, object arg0)
	{
		s_logWriter.WriteLine(format, arg0);
	}

	/// <summary>
	/// Logs a line of text to the standard log output.
	/// </summary>
	public static void Log(string format, object arg0, object arg1)
	{
		s_logWriter.WriteLine(format, arg0, arg1);
	}

	/// <summary>
	/// Logs a line of text to the standard log output.
	/// </summary>
	public static void Log(string format, object arg0, object arg1, object arg2)
	{
		s_logWriter.WriteLine(format, arg0, arg1, arg2);
	}

	/// <summary>
	/// Logs a line of text to the standard log output.
	/// </summary>
	public static void Log(string format, params object[] arg)
	{
		s_logWriter.WriteLine(format, arg);
	}

	/// <summary>
	/// Logs a line of text to the error log output.
	/// </summary>
	public static void LogError(string text)
	{
		s_logErrorWriter.WriteLine(text);
	}

	/// <summary>
	/// Logs a line of text to the error log output.
	/// </summary>
	public static void LogError(string format, object arg0)
	{
		s_logErrorWriter.WriteLine(format, arg0);
	}

	/// <summary>
	/// Logs a line of text to the error log output.
	/// </summary>
	public static void LogError(string format, object arg0, object arg1)
	{
		s_logErrorWriter.WriteLine(format, arg0, arg1);
	}

	/// <summary>
	/// Logs a line of text to the error log output.
	/// </summary>
	public static void LogError(string format, object arg0, object arg1, object arg2)
	{
		s_logErrorWriter.WriteLine(format, arg0, arg1, arg2);
	}

	/// <summary>
	/// Logs a line of text to the error log output.
	/// </summary>
	public static void LogError(string format, params object[] arg)
	{
		s_logErrorWriter.WriteLine(format, arg);
	}

	/// <summary>
	/// Logs a line of text to the standard log output.
	/// Compiled out in non-DEBUG builds.
	/// </summary>
	[Conditional("DEBUG")]
	public static void Debug(string text)
	{
		s_logWriter.WriteLine(text);
	}

	/// <summary>
	/// Logs a line of text to the standard log output.
	/// Compiled out in non-DEBUG builds.
	/// </summary>
	[Conditional("DEBUG")]
	public static void Debug(string format, object arg0)
	{
		s_logWriter.WriteLine(format, arg0);
	}

	/// <summary>
	/// Logs a line of text to the standard log output.
	/// Compiled out in non-DEBUG builds.
	/// </summary>
	[Conditional("DEBUG")]
	public static void Debug(string format, object arg0, object arg1)
	{
		s_logWriter.WriteLine(format, arg0, arg1);
	}

	/// <summary>
	/// Logs a line of text to the standard log output.
	/// Compiled out in non-DEBUG builds.
	/// </summary>
	[Conditional("DEBUG")]
	public static void Debug(string format, object arg0, object arg1, object arg2)
	{
		s_logWriter.WriteLine(format, arg0, arg1, arg2);
	}

	/// <summary>
	/// Logs a line of text to the standard log output.
	/// Compiled out in non-DEBUG builds.
	/// </summary>
	[Conditional("DEBUG")]
	public static void Debug(string format, params object[] arg)
	{
		s_logWriter.WriteLine(format, arg);
	}

	/// <summary>
	/// Flushes any logged output to their underlying streams.
	/// </summary>
	public static void Flush()
	{
		s_logWriter.Flush();
		s_logErrorWriter.Flush();
	}

	/// <summary>
	/// Removes any occurrences of the user's home folder path in the specified StringBuilder.
	/// </summary>
	public static void CensorUserFolderIn(StringBuilder sb)
	{
		if (sb == null)
		{
			throw new ArgumentNullException("sb");
		}
		sb.Replace(s_userHome, "[user's home folder]");
	}

	/// <summary>
	/// Removes any occurrences of the user's home folder path in the specified string and returns the updated string.
	/// </summary>
	public static string CensorUserFolderIn(string s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		return s.Replace(s_userHome, "[user's home folder]");
	}
}
