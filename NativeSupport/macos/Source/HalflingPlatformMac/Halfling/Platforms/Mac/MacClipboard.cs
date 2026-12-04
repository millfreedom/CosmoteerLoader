using System;
using System.IO;
using System.Runtime.InteropServices;
using Halfling.Graphics;

namespace Halfling.Platforms.Mac;

internal static class MacClipboard
{
    private const string ObjectiveC = "/usr/lib/libobjc.A.dylib";
    private const string PlainText = "public.utf8-plain-text";
    private const string Png = "public.png";
    private const string Tiff = "public.tiff";
    private static readonly Lazy<nint> AppKit = new(() =>
        NativeLibrary.Load("/System/Library/Frameworks/AppKit.framework/AppKit"));

    internal static string GetText()
    {
        using var pool = new AutoreleasePool();
        nint value = Send(Pasteboard, Selector("stringForType:"), String(PlainText));
        string text = Marshal.PtrToStringUTF8(Send(value, Selector("UTF8String")));
        return string.IsNullOrEmpty(text) ? null : text;
    }

    internal static void SetText(string text)
    {
        using var pool = new AutoreleasePool();
        nint pasteboard = Pasteboard;
        if (text == null)
            return;
        Send(pasteboard, Selector("clearContents"));
        SendBool(pasteboard, Selector("setString:forType:"), String(text), String(PlainText));
    }

    internal static TextureData GetImage()
    {
        using var pool = new AutoreleasePool();
        nint pasteboard = Pasteboard;
        TextureData image = DecodeImage(Send(pasteboard, Selector("dataForType:"), String(Png)))
            ?? DecodeImage(Send(pasteboard, Selector("dataForType:"), String(Tiff)));
        if (image != null)
            return image;

        nint classes = Send(objc_getClass("NSArray"), Selector("arrayWithObject:"), objc_getClass("NSImage"));
        nint images = Send(pasteboard, Selector("readObjectsForClasses:options:"), classes, 0);
        return DecodeImage(Send(Send(images, Selector("firstObject")), Selector("TIFFRepresentation")));
    }

    private static TextureData DecodeImage(nint data)
    {
        nint length = Send(data, Selector("length"));
        if (length <= 0 || length > int.MaxValue)
            return null;

        byte[] bytes = new byte[(int)length];
        Marshal.Copy(Send(data, Selector("bytes")), bytes, 0, bytes.Length);
        using var stream = new MemoryStream(bytes, writable: false);
        try { return TextureData.LoadFrom(stream); }
        catch (InvalidOperationException) { return null; }
    }

    internal static unsafe void SetImage(TextureData image)
    {
        ArgumentNullException.ThrowIfNull(image);
        using var stream = new MemoryStream();
        image.SaveTo(stream, ImageFileFormat.Png);

        using var pool = new AutoreleasePool();
        nint pasteboard = Pasteboard;
        fixed (byte* buffer = stream.GetBuffer())
        {
            nint data = CreateData(objc_getClass("NSData"), Selector("dataWithBytes:length:"),
                buffer, (nuint)stream.Length);
            if (data == 0)
                return;
            nint item = Send(objc_getClass("NSPasteboardItem"), Selector("new"));
            try
            {
                if (SendBool(item, Selector("setData:forType:"), data, String(Png)) == 0)
                    return;

                nint bitmap = Send(objc_getClass("NSBitmapImageRep"), Selector("imageRepWithData:"), data);
                nint tiff = Send(bitmap, Selector("TIFFRepresentation"));
                if (tiff != 0)
                    SendBool(item, Selector("setData:forType:"), tiff, String(Tiff));

                nint items = Send(objc_getClass("NSArray"), Selector("arrayWithObject:"), item);
                Send(pasteboard, Selector("clearContents"));
                Send(pasteboard, Selector("writeObjects:"), items);
            }
            finally { Drain(item, Selector("release")); }
        }
    }

    private static nint Pasteboard => Send(objc_getClass("NSPasteboard"), Selector("generalPasteboard"));
    private static nint String(string value) => CreateString(objc_getClass("NSString"),
        Selector("stringWithUTF8String:"), value);

    private readonly struct AutoreleasePool : IDisposable
    {
        private readonly nint _handle;

        public AutoreleasePool()
        {
            _ = AppKit.Value;
            _handle = Send(objc_getClass("NSAutoreleasePool"), Selector("new"));
        }

        public void Dispose() => Drain(_handle, Selector("drain"));
    }

    [DllImport(ObjectiveC)]
    private static extern nint objc_getClass(string name);
    [DllImport(ObjectiveC, EntryPoint = "sel_registerName")]
    private static extern nint Selector(string name);
    [DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    private static extern nint Send(nint receiver, nint selector);
    [DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    private static extern nint Send(nint receiver, nint selector, nint argument);
    [DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    private static extern nint Send(nint receiver, nint selector, nint argument, nint secondArgument);
    [DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    private static extern sbyte SendBool(nint receiver, nint selector, nint argument, nint secondArgument);
    [DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    private static extern nint CreateString(nint receiver, nint selector,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
    [DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    private static extern unsafe nint CreateData(nint receiver, nint selector, byte* data, nuint length);
    [DllImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    private static extern void Drain(nint receiver, nint selector);
}
