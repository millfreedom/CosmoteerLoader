#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Halfling.Geometry;

namespace Halfling.Windows.Mac;

internal sealed class CocoaWindow : IDisposable
{
	private const string ObjectiveC = "/usr/lib/libobjc.A.dylib";
	private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
	private const uint UnacceleratedPointerMovementX = 170;
	private const uint UnacceleratedPointerMovementY = 171;
	private const nuint Copy = 1;
	private const nuint Link = 2;
	private const nuint Generic = 4;
	private const nuint Visible = 2;
	private const nuint ResolveWithoutUIOrMounting = (1 << 8) | (1 << 9);
	private const string PlainText = "public.utf8-plain-text";
	private const string FileUrl = "public.file-url";
	private const string Url = "public.url";
	private const string LegacyFileList = "NSFilenamesPboardType";
	private const int GlobalBlock = 1 << 28;
	private const nint KeyDownMask = 1 << 10;
	private const nint CommandOrControl = (1 << 20) | (1 << 18);
	private static readonly Dictionary<nint, CocoaWindow> Views = new();
	private static nint s_contentViewClass;
	private static nint s_keyMonitor;
	private static nint s_keyBlock;

	private readonly nint _window;
	private readonly nint _dragView;
	private readonly nint _originalClass;
	private readonly Func<string, bool> _enter;
	private readonly Action<string> _over;
	private readonly Action<string> _drop;
	private readonly Action _leave;
	private readonly Action<char> _plainKeyText;
	private readonly Action<float, float> _rawMouseMotion;
	private string? _dragText;
	private bool _accept;
	private ExceptionDispatchInfo? _callbackError;

	internal CocoaWindow(nint metalView, Func<string, bool> enter, Action<string> over, Action<string> drop, Action leave,
		Action<char> plainKeyText, Action<float, float> rawMouseMotion)
	{
		_window = Send(metalView, Selector("window"));
		_dragView = Send(metalView, Selector("superview"));
		if (_window == 0 || _dragView == 0)
			throw new InvalidOperationException("SDL's Metal view is detached from its AppKit window.");

		_originalClass = object_getClass(_dragView);
		_enter = enter;
		_over = over;
		_drop = drop;
		_leave = leave;
		_plainKeyText = plainKeyText;
		_rawMouseMotion = rawMouseMotion;
		nint destinationClass = GetContentViewClass(_originalClass);
		Views.Add(_dragView, this);
		object_setClass(_dragView, destinationClass);

		nint pool = Send(objc_getClass("NSAutoreleasePool"), Selector("new"));
		try
		{
			Send(_dragView, Selector("registerForDraggedTypes:"),
				CreateArray(String(FileUrl), String(LegacyFileList), String(PlainText), String(Url)));
			if (s_keyMonitor == 0)
			{
				if (s_keyBlock == 0)
					s_keyBlock = CreateKeyBlock();
				s_keyMonitor = Send(objc_getClass("NSEvent"), Selector("addLocalMonitorForEventsMatchingMask:handler:"), KeyDownMask, s_keyBlock);
				if (s_keyMonitor == 0)
					throw new InvalidOperationException("Cannot register the AppKit keyboard event monitor.");
			}
		}
		catch
		{
			Dispose();
			throw;
		}
		finally
		{
			Send(pool, Selector("drain"));
		}
	}

	internal bool IsVisible => ((nuint)Send(_window, Selector("occlusionState")) & Visible) != 0;
	internal bool IsInLiveResize => SendBool(_dragView, Selector("inLiveResize")) != 0;

	internal (IntVector2 ContentOffset, IntVector2 BorderSize) ReadWindowBorders()
	{
		nint frameSelector = Selector("frame");
		nint contentSelector = Selector("contentRectForFrameRect:");
		NativeRect frame, content;
		if (RuntimeInformation.ProcessArchitecture == Architecture.X64)
		{
			SendRectX64(out frame, _window, frameSelector);
			SendRectX64(out content, _window, contentSelector, frame);
		}
		else
		{
			frame = SendRect(_window, frameSelector);
			content = SendRect(_window, contentSelector, frame);
		}

		return (
			new IntVector2(Pixels(content.X - frame.X), Pixels(frame.Y + frame.Height - content.Y - content.Height)),
			new IntVector2(Pixels(frame.Width - content.Width), Pixels(frame.Height - content.Height)));

		static int Pixels(double length) => Math.Max(0, (int)Math.Ceiling(length));
	}

	internal IntVector2 ReadMouseLocation(int height)
	{
		Point point = SendPoint(_window, Selector("mouseLocationOutsideOfEventStream"));
		return new IntVector2((int)Math.Floor(point.X), (int)Math.Floor(height - point.Y));
	}

	internal void ThrowCallbackError()
	{
		ExceptionDispatchInfo? error = _callbackError;
		_callbackError = null;
		error?.Throw();
	}

	public void Dispose()
	{
		if (Views.Remove(_dragView))
		{
			Send(_dragView, Selector("unregisterDraggedTypes"));
			object_setClass(_dragView, _originalClass);
			if (Views.Count == 0 && s_keyMonitor != 0)
			{
				Send(objc_getClass("NSEvent"), Selector("removeMonitor:"), s_keyMonitor);
				s_keyMonitor = 0;
			}
		}
	}

	private static unsafe nint CreateKeyBlock()
	{
		// AppKit retains this global Objective-C block. Its descriptor and code live for the process.
		nint library = NativeLibrary.Load("/usr/lib/libSystem.B.dylib");
		nint isa = NativeLibrary.GetExport(library, "_NSConcreteGlobalBlock");
		var descriptor = (BlockDescriptor*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(CocoaWindow), sizeof(BlockDescriptor));
		*descriptor = new BlockDescriptor(0, (nuint)sizeof(EventBlock));
		var block = (EventBlock*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(CocoaWindow), sizeof(EventBlock));
		*block = new EventBlock(isa, GlobalBlock, 0, (nint)(delegate* unmanaged<nint, nint, nint>)&ObserveKeyDown, (nint)descriptor);
		return (nint)block;
	}

	[UnmanagedCallersOnly]
	private static nint ObserveKeyDown(nint block, nint ev)
	{
		CocoaWindow? target = null;
		try
		{
			nint window = Send(ev, Selector("window"));
			foreach (CocoaWindow view in Views.Values)
			{
				if (view._window == window)
				{
					target = view;
					break;
				}
			}
			if (target != null && (Send(ev, Selector("modifierFlags")) & CommandOrControl) == 0 &&
				ReadString(Send(ev, Selector("characters"))) is { } text)
			{
				foreach (char character in text)
				{
					// SDL supplies editing controls separately. AppKit function keys use private-use codes.
					if (!char.IsControl(character) && character is not (>= '\uf700' and <= '\uf747'))
						target._plainKeyText(character);
				}
			}
		}
		catch (Exception error)
		{
			if (target != null)
				target._callbackError = ExceptionDispatchInfo.Capture(error);
		}
		return ev;
	}

	private static unsafe nint GetContentViewClass(nint parent)
	{
		if (s_contentViewClass != 0)
			return s_contentViewClass;

		// SDL's Metal view passes hit tests through to the content view.
		// Extend that view instead of changing the window class managed by Cocoa observers.
		nint type = objc_allocateClassPair(parent, "HalflingSdlContentView", 0);
		if (type == 0)
			throw new InvalidOperationException("Cannot allocate the AppKit content view class.");

		string boolSignature = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "B@:@" : "c@:@";
		nint observeMotion = (nint)(delegate* unmanaged<nint, nint, nint, void>)&ObserveMouseMotion;
		if (class_addMethod(type, Selector("draggingEntered:"), (nint)(delegate* unmanaged<nint, nint, nint, nuint>)&DragEntered, "Q@:@") == 0
			|| class_addMethod(type, Selector("draggingUpdated:"), (nint)(delegate* unmanaged<nint, nint, nint, nuint>)&DragUpdated, "Q@:@") == 0
			|| class_addMethod(type, Selector("draggingExited:"), (nint)(delegate* unmanaged<nint, nint, nint, void>)&DragExited, "v@:@") == 0
			|| class_addMethod(type, Selector("draggingEnded:"), (nint)(delegate* unmanaged<nint, nint, nint, void>)&DragExited, "v@:@") == 0
			|| class_addMethod(type, Selector("performDragOperation:"), (nint)(delegate* unmanaged<nint, nint, nint, byte>)&PerformDrop, boolSignature) == 0
			|| class_addMethod(type, Selector("mouseMoved:"), observeMotion, "v@:@") == 0
			|| class_addMethod(type, Selector("mouseDragged:"), observeMotion, "v@:@") == 0
			|| class_addMethod(type, Selector("rightMouseDragged:"), observeMotion, "v@:@") == 0
			|| class_addMethod(type, Selector("otherMouseDragged:"), observeMotion, "v@:@") == 0)
		{
			objc_disposeClassPair(type);
			throw new InvalidOperationException("Cannot install the AppKit content view methods.");
		}

		objc_registerClassPair(type);
		return s_contentViewClass = type;
	}

	[UnmanagedCallersOnly]
	private static void ObserveMouseMotion(nint self, nint selector, nint ev)
	{
		if (!Views.TryGetValue(self, out CocoaWindow? target)) return;
		try
		{
			nint mouse = Send(ev, Selector("CGEvent"));
			if (mouse != 0 && SendBool(target._window, Selector("isKeyWindow")) != 0)
			{
				long x = CGEventGetIntegerValueField(mouse, UnacceleratedPointerMovementX);
				long y = CGEventGetIntegerValueField(mouse, UnacceleratedPointerMovementY);
				if (x != 0 || y != 0)
					target._rawMouseMotion(x, y);
			}
			// Forward the original event unchanged to SDL's AppKit responder chain.
			SuperCall parent = new(self, target._originalClass);
			SendSuper(ref parent, selector, ev);
		}
		catch (Exception error)
		{
			target._callbackError = ExceptionDispatchInfo.Capture(error);
		}
	}

	[UnmanagedCallersOnly]
	private static nuint DragEntered(nint self, nint selector, nint sender)
	{
		if (!Views.TryGetValue(self, out CocoaWindow? target)) return 0;
		try
		{
			target._dragText = ReadDrag(sender);
			target._accept = target._dragText != null && target._enter(target._dragText);
			return target.GetOperation(sender);
		}
		catch (Exception error)
		{
			target._callbackError = ExceptionDispatchInfo.Capture(error);
			return 0;
		}
	}

	[UnmanagedCallersOnly]
	private static nuint DragUpdated(nint self, nint selector, nint sender)
	{
		if (!Views.TryGetValue(self, out CocoaWindow? target)) return 0;
		try
		{
			if (target._dragText != null)
				target._over(target._dragText);
			return target.GetOperation(sender);
		}
		catch (Exception error)
		{
			target._callbackError = ExceptionDispatchInfo.Capture(error);
			return 0;
		}
	}

	[UnmanagedCallersOnly]
	private static void DragExited(nint self, nint selector, nint sender)
	{
		if (!Views.TryGetValue(self, out CocoaWindow? target) || target._dragText == null) return;
		target._dragText = null;
		target._accept = false;
		try
		{
			target._leave();
		}
		catch (Exception error)
		{
			target._callbackError = ExceptionDispatchInfo.Capture(error);
		}
	}

	[UnmanagedCallersOnly]
	private static byte PerformDrop(nint self, nint selector, nint sender)
	{
		if (!Views.TryGetValue(self, out CocoaWindow? target) || !target._accept || target._dragText == null) return 0;
		string text = target._dragText;
		target._dragText = null;
		target._accept = false;
		try
		{
			Send(target._window, Selector("makeKeyAndOrderFront:"), 0);
			target._drop(text);
			return 1;
		}
		catch (Exception error)
		{
			target._callbackError = ExceptionDispatchInfo.Capture(error);
			return 0;
		}
	}

	private nuint GetOperation(nint sender)
	{
		if (!_accept) return 0;
		nuint allowed = (nuint)Send(sender, Selector("draggingSourceOperationMask"));
		if ((allowed & Link) != 0) return Link;
		if ((allowed & Copy) != 0) return Copy;
		return allowed & Generic;
	}

	private static string? ReadDrag(nint sender)
	{
		nint pasteboard = Send(sender, Selector("draggingPasteboard"));
		nint urlType = objc_getClass("NSURL");
		nint urls = Send(pasteboard, Selector("readObjectsForClasses:options:"), CreateArray(urlType), 0);
		nuint urlCount = (nuint)Send(urls, Selector("count"));
		if (urlCount > 0)
		{
			List<string> paths = new();
			for (nuint i = 0; i < urlCount; i++)
			{
				nint url = Send(urls, Selector("objectAtIndex:"), (nint)i);
				if (SendBool(url, Selector("isFileURL")) == 0)
					continue;
				nint resolved = ResolveAlias(urlType, Selector("URLByResolvingAliasFileAtURL:options:error:"), url, ResolveWithoutUIOrMounting, 0);
				if (ReadString(Send(resolved != 0 ? resolved : url, Selector("path"))) is { } path)
					paths.Add(path);
			}
			if (paths.Count > 0)
				return string.Join(';', paths);
		}
		nint files = Send(pasteboard, Selector("propertyListForType:"), String(LegacyFileList));
		nuint fileCount = SendBool(files, Selector("isKindOfClass:"), objc_getClass("NSArray")) == 0
			? 0 : (nuint)Send(files, Selector("count"));
		if (fileCount > 0)
		{
			List<string> paths = new();
			for (nuint i = 0; i < fileCount; i++)
			{
				nint value = Send(files, Selector("objectAtIndex:"), (nint)i);
				if (SendBool(value, Selector("isKindOfClass:"), objc_getClass("NSString")) != 0 && ReadString(value) is { } path)
					paths.Add(path);
			}
			if (paths.Count > 0)
				return string.Join(';', paths);
		}
		string? text = ReadString(Send(pasteboard, Selector("stringForType:"), String(PlainText)));
		if (text != null || urlCount == 0)
			return text;
		nint firstUrl = Send(urls, Selector("objectAtIndex:"), 0);
		return ReadString(Send(firstUrl, Selector("absoluteString")));
	}

	private static string? ReadString(nint value) => Marshal.PtrToStringUTF8(Send(value, Selector("UTF8String")));

	private static nint String(string value) => SendString(objc_getClass("NSString"), Selector("stringWithUTF8String:"), value);

	private static unsafe nint CreateArray(params nint[] objects)
	{
		fixed (nint* elements = objects)
			return Send(objc_getClass("NSArray"), Selector("arrayWithObjects:count:"), (nint)elements, objects.Length);
	}

	[StructLayout(LayoutKind.Sequential)]
	private readonly record struct Point(double X, double Y);

	[StructLayout(LayoutKind.Sequential)]
	private readonly record struct NativeRect(double X, double Y, double Width, double Height);

	[StructLayout(LayoutKind.Sequential)]
	private readonly record struct SuperCall(nint Receiver, nint ParentClass);

	[StructLayout(LayoutKind.Sequential)]
	private readonly record struct BlockDescriptor(nuint Reserved, nuint Size);

	[StructLayout(LayoutKind.Sequential)]
	private readonly record struct EventBlock(nint Isa, int Flags, int Reserved, nint Invoke, nint Descriptor);

	[DllImport(CoreGraphics)] private static extern long CGEventGetIntegerValueField(nint ev, uint field);
	[DllImport(ObjectiveC)] private static extern nint objc_getClass(string name);
	[DllImport(ObjectiveC, EntryPoint = "sel_registerName")] private static extern nint Selector(string name);
	[DllImport(ObjectiveC)] private static extern nint object_getClass(nint instance);
	[DllImport(ObjectiveC)] private static extern nint object_setClass(nint instance, nint type);
	[DllImport(ObjectiveC)] private static extern nint objc_allocateClassPair(nint parent, string name, nuint extraBytes);
	[DllImport(ObjectiveC)] private static extern void objc_disposeClassPair(nint type);
	[DllImport(ObjectiveC)] private static extern void objc_registerClassPair(nint type);
	[DllImport(ObjectiveC)] private static extern byte class_addMethod(nint type, nint selector, nint implementation, string signature);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")] private static extern nint Send(nint receiver, nint selector);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")] private static extern nint Send(nint receiver, nint selector, nint value);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")] private static extern nint Send(nint receiver, nint selector, nint first, nint second);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")] private static extern NativeRect SendRect(nint receiver, nint selector);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")] private static extern NativeRect SendRect(nint receiver, nint selector, NativeRect rect);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend_stret")] private static extern void SendRectX64(out NativeRect result, nint receiver, nint selector);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend_stret")] private static extern void SendRectX64(out NativeRect result, nint receiver, nint selector, NativeRect rect);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")] private static extern byte SendBool(nint receiver, nint selector);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")] private static extern byte SendBool(nint receiver, nint selector, nint value);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")] private static extern nint SendString(nint receiver, nint selector, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")] private static extern Point SendPoint(nint receiver, nint selector);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSendSuper")] private static extern void SendSuper(ref SuperCall parent, nint selector, nint ev);
	[DllImport(ObjectiveC, EntryPoint = "objc_msgSend")] private static extern nint ResolveAlias(nint receiver, nint selector, nint url, nuint options, nint error);
}
