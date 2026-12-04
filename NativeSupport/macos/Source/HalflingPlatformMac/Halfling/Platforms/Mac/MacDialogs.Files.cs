using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Runtime.InteropServices;

namespace Halfling.Platforms.Mac;

internal sealed partial class MacDialogs
{
	private const int ModalOk = 1;
	private const string FileTypeChanged = "halflingFileTypeChanged:";
	private const string ShouldEnableUrl = "panel:shouldEnableURL:";
	private static readonly Lazy<nint> Foundation = new(() => NativeLibrary.Load("/System/Library/Frameworks/Foundation.framework/Foundation"));
	private static readonly Lazy<nint> TypeIdentifiers = new(() => NativeLibrary.Load("/System/Library/Frameworks/UniformTypeIdentifiers.framework/UniformTypeIdentifiers"));
	private static readonly Lazy<nint> FilePickerTargetClass = new(RegisterFilePickerTarget);
	private static readonly Dictionary<nint, FileTypePicker> FilePickers = new();

	internal static void MoveFileToTrash(string path)
	{
		path = Path.GetFullPath(path);
		if (!File.Exists(path))
			throw new FileNotFoundException($"Could not find the file '{path}'.", path);

		_ = Foundation.Value;
		using AutoreleasePool pool = new(Send(Class("NSAutoreleasePool"), "new"));
		nint manager = Send(Class("NSFileManager"), "defaultManager");
		nint url = Send(Class("NSURL"), "fileURLWithPath:", ToNativeString(path));
		if (TrashItem(manager, Selector("trashItemAtURL:resultingItemURL:error:"), url, 0, out nint error) == 0)
		{
			string message = ReadString(Send(error, "localizedDescription"));
			throw new IOException(message ?? $"Could not move '{path}' to Trash.");
		}
	}

	public (string Filename, int FilterIndex)? ChooseFile(bool save, string filter, string initialDirectory, string filename,
		int filterIndex, bool restoreDirectory)
	{
		FileTypeFilter[] filters = FileTypeFilter.Parse(filter);
		using AutoreleasePool pool = BeginDialog();
		nint panel = save ? Send(Class("NSSavePanel"), "savePanel") : Send(Class("NSOpenPanel"), "openPanel");
		if (!save)
		{
			SendBool(panel, "setCanChooseFiles:", 1);
			SendBool(panel, "setCanChooseDirectories:", 0);
			SendBool(panel, "setAllowsMultipleSelection:", 0);
		}
		else
		{
			SendBool(panel, "setCanSelectHiddenExtension:", 0);
			SendBool(panel, "setExtensionHidden:", 0);
		}
		string openFilename = null;
		if (!save && !string.IsNullOrEmpty(filename))
		{
			openFilename = Path.GetFileName(filename);
			string fileDirectory = Path.GetDirectoryName(filename);
			if (!string.IsNullOrEmpty(fileDirectory))
			{
				string directory = Directory.Exists(initialDirectory) ? Path.Combine(initialDirectory, fileDirectory) : fileDirectory;
				if (Directory.Exists(directory))
					initialDirectory = directory;
			}
		}

		nint nativeDirectory = 0;
		if (Directory.Exists(initialDirectory))
		{
			nativeDirectory = ToNativeString(Path.GetFullPath(initialDirectory));
			nint url = Send(Class("NSURL"), "fileURLWithPath:", nativeDirectory);
			SendVoid(panel, "setDirectoryURL:", url);
		}
		if (save && !string.IsNullOrEmpty(filename))
		{
			SendVoid(panel, "setNameFieldStringValue:", ToNativeString(filename));
		}

		// AppKit presents a URL and leaves the process working directory in place.
		using FileTypePicker picker = new(panel, filters, filterIndex, save);
		nint initialOpenFile = string.IsNullOrEmpty(openFilename) ? 0 : ToNativeString(openFilename);
		while (true)
		{
			nint result;
			if (initialOpenFile != 0)
			{
				// The Open panel's preselection API takes the current filter along with the filename.
				nint types = Send(panel, "allowedFileTypes");
				result = RunOpenPanel(panel, Selector("runModalForDirectory:file:types:"), nativeDirectory,
					initialOpenFile, Send(types, "count") == 0 ? 0 : types);
				initialOpenFile = 0;
			}
			else
			{
				result = Send(panel, "runModal");
			}
			if (picker.Error != null)
				throw new InvalidOperationException("The macOS file filter could not be changed.", picker.Error);
			if (result != ModalOk)
				return null;

			string selected = GetUrlPath(Send(panel, "URL"));
			if (string.IsNullOrEmpty(selected))
				return null;
			if (picker.CurrentFilter is not { } active || active.Matches(Path.GetFileName(selected)))
				return (selected, picker.FilterIndex);

			// AppKit recognizes the last extension. A compound suffix needs confirmation
			// for the corrected filename so AppKit checks that path before overwriting.
			if (save && active.DefaultSuffix is { } suffix)
			{
				string name = Path.GetFileName(selected);
				string extension = Path.GetExtension(suffix);
				if (name.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
				{
					SendVoid(panel, "setNameFieldStringValue:", ToNativeString(name[..^extension.Length] + suffix));
				}
			}
			ShowAlert("Choose a supported file type", active.Title, null, new[] { "OK" });
		}
	}

	private static string GetUrlPath(nint url) => ReadString(Send(url, "path"));

	private static string ReadString(nint value) => Marshal.PtrToStringUTF8(Send(value, "UTF8String"));

	private sealed class FileTypeFilter(string title, string[] patterns)
	{
		internal string Title { get; } = title;

		internal string DefaultSuffix => GetExtension(patterns[0]) == null ? null : patterns[0][1..];

		internal bool Matches(string name) =>
			patterns.Any(pattern => pattern == "*.*" || FileSystemName.MatchesSimpleExpression(pattern, name, ignoreCase: true));

		internal void Apply(nint panel)
		{
			_ = TypeIdentifiers.Value;
			nint types = Send(Class("NSMutableArray"), "array");
			string[] extensions = patterns.Select(GetExtension).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
			if (!extensions.Contains(null))
			{
				foreach (string extension in extensions)
				{
					nint type = Send(Class("UTType"), "typeWithFilenameExtension:", ToNativeString(extension));
					if (type != 0 && SendBoolResult(types, Selector("containsObject:"), type) == 0)
						SendVoid(types, "addObject:", type);
				}
			}
			SendVoid(panel, "setAllowedContentTypes:", types);
		}

		private static string GetExtension(string pattern)
		{
			if (!pattern.StartsWith("*.", StringComparison.Ordinal) || pattern.Length < 3 ||
				pattern.AsSpan(2).ContainsAny('*', '?') || pattern.EndsWith('.'))
				return null;
			return pattern[(pattern.LastIndexOf('.') + 1)..];
		}

		internal static FileTypeFilter[] Parse(string filter)
		{
			if (string.IsNullOrEmpty(filter))
				return Array.Empty<FileTypeFilter>();
			string[] entries = filter.Split('|');
			if (entries.Length % 2 != 0)
				throw new ArgumentException("File filters must contain a display name and a pattern for each type.", nameof(filter));

			var filters = new FileTypeFilter[entries.Length / 2];
			for (int i = 0; i < filters.Length; i++)
			{
				string[] patterns = entries[2 * i + 1].Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
				if (patterns.Length == 0)
					throw new ArgumentException("Each file filter needs at least one pattern.", nameof(filter));
				filters[i] = new FileTypeFilter(entries[2 * i], patterns);
			}
			return filters;
		}
	}

	private sealed class FileTypePicker : IDisposable
	{
		private readonly nint _panel;
		private readonly FileTypeFilter[] _filters;
		private readonly bool _save;
		private nint _target;
		private nint _button;

		internal FileTypePicker(nint panel, FileTypeFilter[] filters, int filterIndex, bool save)
		{
			_panel = panel;
			_filters = filters;
			_save = save;
			FilterIndex = filters.Length == 0 ? filterIndex : Math.Clamp(filterIndex, 1, filters.Length);
			if (filters.Length == 0)
				return;

			try
			{
				CurrentFilter.Apply(panel);
				if (!save || filters.Length > 1)
				{
					_target = Send(FilePickerTargetClass.Value, "new");
					FilePickers.Add(_target, this);
				}
				if (!save)
					SendVoid(panel, "setDelegate:", _target);
				if (filters.Length > 1)
					AddAccessory();
			}
			catch
			{
				Dispose();
				throw;
			}
		}

		internal int FilterIndex { get; private set; }
		internal FileTypeFilter CurrentFilter => _filters.Length == 0 ? null : _filters[FilterIndex - 1];
		internal Exception Error { get; private set; }

		private void AddAccessory()
		{
			nint view = SendWithRect(Send(Class("NSView"), "alloc"), Selector("initWithFrame:"), new NativeRect(0, 0, 400, 40));
			try
			{
				_button = InitPopup(Send(Class("NSPopUpButton"), "alloc"), Selector("initWithFrame:pullsDown:"),
					new NativeRect(12, 8, 376, 26), 0);
				foreach (FileTypeFilter filter in _filters)
					SendVoid(_button, "addItemWithTitle:", ToNativeString(filter.Title));
				SendVoid(_button, "selectItemAtIndex:", FilterIndex - 1);
				SendVoid(_button, "setAccessibilityLabel:", ToNativeString("File Type"));
				SendVoid(_button, "setTarget:", _target);
				SendVoid(_button, "setAction:", Selector(FileTypeChanged));
				SendVoid(view, "addSubview:", _button);
				SendVoid(_panel, "setAccessoryView:", view);
				if (!_save)
					SendBool(_panel, "setAccessoryViewDisclosed:", 1);
			}
			finally { SendVoid(view, "release"); }
		}

		internal void SelectFilter(int index)
		{
			try
			{
				FilterIndex = index + 1;
				CurrentFilter.Apply(_panel);
				SendVoid(_panel, "validateVisibleColumns");
			}
			catch (Exception ex)
			{
				Error = ex;
				SendVoid(Send(Class("NSApplication"), "sharedApplication"), "stopModalWithCode:", 0);
			}
		}

		public void Dispose()
		{
			if (_button != 0)
			{
				SendVoid(_panel, "setAccessoryView:", 0);
				SendVoid(_button, "release");
			}
			if (_target != 0)
			{
				if (!_save)
					SendVoid(_panel, "setDelegate:", 0);
				FilePickers.Remove(_target);
				SendVoid(_target, "release");
			}
		}
	}

	private static unsafe nint RegisterFilePickerTarget()
	{
		nint type = AllocateClass(Class("NSObject"), "HalflingFilePickerTarget", 0);
		AddMethod(type, Selector(FileTypeChanged), (nint)(delegate* unmanaged<nint, nint, nint, void>)&OnFileTypeChanged, "v@:@");
		string boolSignature = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "B@:@@" : "c@:@@";
		AddMethod(type, Selector(ShouldEnableUrl), (nint)(delegate* unmanaged<nint, nint, nint, nint, byte>)&OnShouldEnableUrl, boolSignature);
		RegisterClass(type);
		return type;
	}

	[UnmanagedCallersOnly]
	private static void OnFileTypeChanged(nint target, nint selector, nint sender)
	{
		if (FilePickers.TryGetValue(target, out FileTypePicker picker))
			picker.SelectFilter((int)Send(sender, "indexOfSelectedItem"));
	}

	[UnmanagedCallersOnly]
	private static byte OnShouldEnableUrl(nint target, nint selector, nint panel, nint url)
	{
		try
		{
			if (FilePickers.TryGetValue(target, out FileTypePicker picker))
			{
				string path = GetUrlPath(url);
				return (byte)(Directory.Exists(path) || picker.CurrentFilter.Matches(Path.GetFileName(path)) ? 1 : 0);
			}
		}
		catch
		{
			return 0;
		}
		return 1;
	}

	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
	private static extern byte TrashItem(nint receiver, nint selector, nint url, nint resultingUrl, out nint error);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
	private static extern nint RunOpenPanel(nint receiver, nint selector, nint directory, nint filename, nint types);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
	private static extern nint InitPopup(nint receiver, nint selector, NativeRect frame, byte pullsDown);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
	private static extern byte SendBoolResult(nint receiver, nint selector, nint argument);
	[DllImport(ObjectiveC, EntryPoint = "objc_allocateClassPair")]
	private static extern nint AllocateClass(nint superclass, string name, nuint extraBytes);
	[DllImport(ObjectiveC, EntryPoint = "class_addMethod")]
	private static extern byte AddMethod(nint type, nint selector, nint implementation, string encoding);
	[DllImport(ObjectiveC, EntryPoint = "objc_registerClassPair")]
	private static extern void RegisterClass(nint type);
}
