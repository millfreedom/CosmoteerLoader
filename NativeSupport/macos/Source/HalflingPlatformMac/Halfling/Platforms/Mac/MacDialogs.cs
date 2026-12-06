using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace Halfling.Platforms.Mac;

internal sealed partial class MacDialogs : IDesktopDialogs
{
	private const string ObjectiveC = "/usr/lib/libobjc.A.dylib";
	private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
	private const int FirstAlertButton = 1000;
	private const int CriticalAlertStyle = 2;
	private const int RegularActivation = 0;
	private const int ProhibitedActivation = 2;
	private const int ViewWidthSizable = 2;
	private static readonly Lazy<nint> AppKit = new(() => NativeLibrary.Load("/System/Library/Frameworks/AppKit.framework/AppKit"));

	public void ShowError(string message, string details, string logFile, string recoveryButtonText, Action recover)
	{
		ArgumentNullException.ThrowIfNull(message);
		bool onMainThread = IsMainThread();
		List<string> buttons = new() { "OK" };
		int detailsButton = -1;
		if (!onMainThread && !string.IsNullOrEmpty(details))
		{
			detailsButton = buttons.Count;
			buttons.Add("Open Crash Details");
		}
		int logButton = -1;
		int recoveryButton = -1;
		if (logFile != null && (detailsButton < 0 || recover == null))
		{
			logButton = buttons.Count;
			buttons.Add("Open Log File");
		}
		if (recover != null)
		{
			recoveryButton = buttons.Count;
			buttons.Add(recoveryButtonText);
		}
		string reportPath = null;
		while (true)
		{
			int selected = onMainThread
				? ShowAlert("Application Error", message, details, buttons)
				: ShowWorkerAlert("Application Error", message, buttons);
			if (detailsButton >= 0 && selected == detailsButton)
			{
				reportPath = OpenCrashDetails(reportPath, details, logFile);
				continue;
			}
			if (logButton >= 0 && selected == logButton)
			{
				Util.ShellExecute(logFile);
				continue;
			}
			if (recover != null && selected == recoveryButton)
			{
				recover();
			}
			return;
		}
	}

	private static string OpenCrashDetails(string reportPath, string details, string logFile)
	{
		try
		{
			reportPath ??= WriteCrashDetails(details, logFile);
			Util.ShellExecute(reportPath);
		}
		catch (Exception error)
		{
			Console.Error.WriteLine($"Could not open the macOS crash details: {error}");
			Console.Error.WriteLine(details);
			if (logFile != null)
			{
				try
				{
					Util.ShellExecute(logFile);
				}
				catch (Exception logError)
				{
					Console.Error.WriteLine($"Could not open the log file {logFile}: {logError}");
				}
			}
		}
		return reportPath;
	}

	private static string WriteCrashDetails(string details, string logFile)
	{
		if (!OperatingSystem.IsMacOS())
			throw new PlatformNotSupportedException("The macOS crash report is only available on macOS.");

		string path = Path.Combine(Directory.CreateTempSubdirectory("cosmoteer-crash-").FullName, "Crash Details.txt");
		using var writer = new StreamWriter(path, new FileStreamOptions
		{
			Mode = FileMode.CreateNew,
			Access = FileAccess.Write,
			UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
		});
		writer.Write(details);
		if (logFile != null)
		{
			writer.WriteLine();
			writer.WriteLine();
			writer.Write("Log file: ");
			writer.WriteLine(logFile);
		}
		return path;
	}

	private static int ShowWorkerAlert(string title, string message, IReadOnlyList<string> buttons)
	{
		// AppKit cannot run on the faulting worker. The system notification waits
		// for a response without requiring the game's main thread to process events.
		using var header = new NotificationString(title);
		using var description = new NotificationString(message);
		using var alternate = new NotificationString(buttons.Count > 1 ? buttons[1] : null);
		using var other = new NotificationString(buttons.Count > 2 ? buttons[2] : null);
		int status = CFUserNotificationDisplayAlert(0, 0, 0, 0, 0, header.Handle, description.Handle,
			0, alternate.Handle, other.Handle, out nuint response);
		if (status != 0)
			throw new InvalidOperationException($"The system could not display the crash alert ({status}).");
		return (int)(response & 3);
	}

	private static int ShowAlert(string title, string message, string details, IReadOnlyList<string> buttons)
	{
		using AutoreleasePool pool = BeginDialog();
		nint alert = Send(Class("NSAlert"), "new");
		try
		{
			SendVoid(alert, "setAlertStyle:", CriticalAlertStyle);
			SendVoid(alert, "setMessageText:", ToNativeString(title));
			SendVoid(alert, "setInformativeText:", ToNativeString(message));
			if (!string.IsNullOrEmpty(details))
			{
				AddDetails(alert, details);
			}
			foreach (string button in buttons)
			{
				Send(alert, "addButtonWithTitle:", ToNativeString(button));
			}
			return checked((int)Send(alert, "runModal") - FirstAlertButton);
		}
		finally
		{
			SendVoid(alert, "release");
		}
	}

	private static void AddDetails(nint alert, string details)
	{
		NativeRect frame = new(0, 0, 540, 220);
		nint scroll = SendWithRect(Send(Class("NSScrollView"), "alloc"), Selector("initWithFrame:"), frame);
		nint text = SendWithRect(Send(Class("NSTextView"), "alloc"), Selector("initWithFrame:"), frame);
		try
		{
			SendBool(scroll, "setHasVerticalScroller:", 1);
			SendBool(text, "setEditable:", 0);
			SendBool(text, "setSelectable:", 1);
			SendBool(text, "setVerticallyResizable:", 1);
			SendBool(text, "setHorizontallyResizable:", 0);
			SendVoid(text, "setAutoresizingMask:", ViewWidthSizable);
			SendBool(Send(text, "textContainer"), "setWidthTracksTextView:", 1);
			SendVoid(text, "setString:", ToNativeString(details));
			SendVoid(scroll, "setDocumentView:", text);
			SendVoid(alert, "setAccessoryView:", scroll);
		}
		finally
		{
			SendVoid(text, "release");
			SendVoid(scroll, "release");
		}
	}

	private static AutoreleasePool BeginDialog()
	{
		if (!OperatingSystem.IsMacOS())
		{
			throw new PlatformNotSupportedException("Desktop dialogs are unavailable on this operating system.");
		}
		if (!IsMainThread())
		{
			throw new InvalidOperationException("AppKit dialogs must run on the macOS main thread.");
		}
		_ = AppKit.Value;
		AutoreleasePool pool = new(Send(Class("NSAutoreleasePool"), "new"));
		nint application = Send(Class("NSApplication"), "sharedApplication");
		if (Send(application, "activationPolicy") == ProhibitedActivation)
		{
			Send(application, "setActivationPolicy:", RegularActivation);
		}
		if (OperatingSystem.IsMacOSVersionAtLeast(14))
		{
			SendVoid(application, "activate");
		}
		else
		{
			SendBool(application, "activateIgnoringOtherApps:", 1);
		}
		return pool;
	}

	private static nint Send(nint receiver, string selector) => SendRaw(receiver, Selector(selector));
	private static nint Send(nint receiver, string selector, nint argument) => SendWithArg(receiver, Selector(selector), argument);
	private static void SendVoid(nint receiver, string selector) => SendVoidRaw(receiver, Selector(selector));
	private static void SendVoid(nint receiver, string selector, nint argument) => SendVoidWithArg(receiver, Selector(selector), argument);
	private static void SendBool(nint receiver, string selector, byte flag) => SendVoidWithBool(receiver, Selector(selector), flag);
	private static nint ToNativeString(string text) => SendString(Class("NSString"), Selector("stringWithUTF8String:"), text);

	private readonly record struct AutoreleasePool(nint Handle) : IDisposable
	{
		public void Dispose() => SendVoid(Handle, "drain");
	}

	private readonly struct NotificationString : IDisposable
	{
		internal readonly nint Handle;

		internal unsafe NotificationString(string text)
		{
			fixed (char* characters = text)
				Handle = text == null ? 0 : CFStringCreateWithCharacters(0, characters, text.Length);
		}

		public void Dispose()
		{
			if (Handle != 0)
				CFRelease(Handle);
		}
	}

	[StructLayout(LayoutKind.Sequential)]
	private readonly record struct NativeRect(double X, double Y, double Width, double Height);

	private static bool IsMainThread() => MainThread() != 0;

	[DllImport(CoreFoundation)]
	private static extern int CFUserNotificationDisplayAlert(double timeout, nuint flags, nint icon,
		nint sound, nint localization, nint header, nint message, nint defaultButton, nint alternateButton,
		nint otherButton, out nuint response);
	[DllImport(CoreFoundation)]
	private static extern unsafe nint CFStringCreateWithCharacters(nint allocator, char* characters, nint length);
	[DllImport(CoreFoundation)]
	private static extern void CFRelease(nint value);
	[DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "pthread_main_np")]
	private static extern int MainThread();
	[DllImport(ObjectiveC, EntryPoint = "objc_getClass")]
	private static extern nint Class([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
	[DllImport(ObjectiveC, EntryPoint = "sel_registerName")]
	private static extern nint Selector([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
	private static extern nint SendRaw(nint receiver, nint selector);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
	private static extern nint SendWithArg(nint receiver, nint selector, nint argument);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
	private static extern void SendVoidRaw(nint receiver, nint selector);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
	private static extern void SendVoidWithArg(nint receiver, nint selector, nint argument);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
	private static extern void SendVoidWithBool(nint receiver, nint selector, byte argument);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
	private static extern nint SendString(nint receiver, nint selector, [MarshalAs(UnmanagedType.LPUTF8Str)] string argument);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
	private static extern nint SendWithRect(nint receiver, nint selector, NativeRect rect);
}
