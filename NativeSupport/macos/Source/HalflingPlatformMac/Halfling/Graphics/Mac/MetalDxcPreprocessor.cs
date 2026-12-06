using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Halfling.Platforms.Mac;

namespace Halfling.Graphics.Mac;

internal static unsafe partial class MetalDxcPreprocessor
{
    private const uint Utf8 = 65001;
    private const int NoInterface = unchecked((int)0x80004002);
    private const int UnspecifiedFailure = unchecked((int)0x80004005);
    private const int FileNotFound = unchecked((int)0x80070002);
    private static readonly Guid Unknown = new("00000000-0000-0000-C000-000000000046");
    private static readonly Guid IncludeHandler = new("7f61fc7d-950d-467f-b3e3-3c02fb49187c");
    private static readonly Guid CompilerClass = new("73e22d93-e6ce-47f3-b5bf-f0664f39c1b0");
    private static readonly Guid CompilerInterface = new("228b4687-5a6a-4730-900c-9702b2203f54");
    private static readonly Guid UtilsClass = new("6245d6af-66e0-48fd-80b4-4d271796748c");
    private static readonly Guid UtilsInterface = new("4605c4cb-2019-492a-ada4-65f20bb7d67f");
    private static readonly Guid ResultInterface = new("58346cda-dde7-4497-9461-6f87af5e0659");
    private static readonly nint IncludeVTable = CreateIncludeVTable();

    private static readonly Lazy<nint> CreateInstance = new(() =>
    {
        const string library = "libdxcompiler.dylib";
        string bundled = Path.Combine(MacAssetPaths.RuntimeDirectory, "Helpers", "lib", library);
        if (File.Exists(bundled))
            return NativeLibrary.GetExport(NativeLibrary.Load(bundled), "DxcCreateInstance");

        foreach (string bin in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            string command = Path.GetFullPath(Path.Combine(bin, "dxc"));
            if (!File.Exists(command))
                continue;
            string executable = File.ResolveLinkTarget(command, returnFinalTarget: true)?.FullName ?? command;
            string adjacent = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(executable), "../lib", library));
            if (File.Exists(adjacent))
                return NativeLibrary.GetExport(NativeLibrary.Load(adjacent), "DxcCreateInstance");
            break;
        }
        return NativeLibrary.GetExport(NativeLibrary.Load(library), "DxcCreateInstance");
    });

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct DxcBuffer(byte* data, nuint size)
    {
        private readonly byte* _data = data;
        private readonly nuint _size = size;
        private readonly uint _encoding = Utf8;
    }

    private sealed class IncludeContext(nint utils, Func<string, byte[]> resolve)
    {
        internal nint Utils { get; } = utils;
        internal Func<string, byte[]> Resolve { get; } = resolve;
        internal Exception Error { get; set; }
    }

    internal static string Preprocess(byte[] source, string filePath, string entryPoint,
        IReadOnlyList<string> shaderArguments, Func<string, byte[]> resolve)
    {
        var arguments = shaderArguments.Concat(["-P", "-E", entryPoint, filePath]).ToArray();
        // DXC's non-Windows ABI uses a 32-bit wchar_t.
        byte[] argumentText = new byte[arguments.Sum(argument => Encoding.UTF32.GetByteCount(argument) + sizeof(uint))];
        nint[] argumentPointers = new nint[arguments.Length];
        nint compiler = 0, utils = 0, result = 0;
        GCHandle contextHandle = default;
        nint* handler = stackalloc nint[2] { IncludeVTable, 0 };
        try
        {
            compiler = Create(CompilerClass, CompilerInterface);
            utils = Create(UtilsClass, UtilsInterface);
            var context = new IncludeContext(utils, resolve);
            contextHandle = GCHandle.Alloc(context);
            handler[1] = (nint)contextHandle;
            fixed (byte* input = source, text = argumentText)
            fixed (nint* argv = argumentPointers)
            {
                int offset = 0;
                for (int i = 0; i < arguments.Length; i++)
                {
                    argv[i] = (nint)(text + offset);
                    offset += Encoding.UTF32.GetBytes(arguments[i], argumentText.AsSpan(offset)) + sizeof(uint);
                }
                var buffer = new DxcBuffer(input, (nuint)source.Length);
                Guid iid = ResultInterface;
                var compile = (delegate* unmanaged<nint, DxcBuffer*, nint*, uint, nint*, Guid*, nint*, int>)Method(compiler, 3);
                Check(compile(compiler, &buffer, argv, (uint)arguments.Length, handler, &iid, &result), "start preprocessing");
            }

            if (result == 0)
                throw new InvalidOperationException($"DXC produced no preprocessing result for '{filePath}'.");
            int status = 0;
            var getStatus = (delegate* unmanaged<nint, int*, int>)Method(result, 3);
            Check(getStatus(result, &status), "read preprocessing status");
            string textResult = status >= 0 ? ReadBlob(result, 4) : null;
            if (status < 0 || textResult == null || context.Error != null)
            {
                string details = ReadBlob(result, 5);
                throw new InvalidOperationException($"DXC failed for '{filePath}' ({entryPoint}):{Environment.NewLine}{details}", context.Error);
            }
            return textResult;
        }
        finally
        {
            Release(result);
            Release(compiler);
            Release(utils);
            if (contextHandle.IsAllocated)
                contextHandle.Free();
        }
    }

    private static nint Create(Guid clsid, Guid iid)
    {
        var create = (delegate* unmanaged<Guid*, Guid*, nint*, int>)CreateInstance.Value;
        nint instance = 0;
        Check(create(&clsid, &iid, &instance), $"create interface {iid}");
        return instance;
    }

    private static string ReadBlob(nint result, int slot)
    {
        nint blob = 0;
        var getBlob = (delegate* unmanaged<nint, nint*, int>)Method(result, slot);
        if (getBlob(result, &blob) < 0 || blob == 0)
            return null;
        try
        {
            var getPointer = (delegate* unmanaged<nint, byte*>)Method(blob, 3);
            var getSize = (delegate* unmanaged<nint, nuint>)Method(blob, 4);
            var bytes = new ReadOnlySpan<byte>(getPointer(blob), checked((int)getSize(blob)));
            return Encoding.UTF8.GetString(bytes.TrimEnd((byte)0));
        }
        finally
        {
            Release(blob);
        }
    }

    private static nint Method(nint instance, int slot) => (*(nint**)instance)[slot];

    private static void Release(nint instance)
    {
        if (instance != 0)
            ((delegate* unmanaged<nint, uint>)Method(instance, 2))(instance);
    }

    private static void Check(int result, string operation)
    {
        if (result < 0)
            throw new InvalidOperationException($"DXC could not {operation} (0x{result:X8}).");
    }

    private static nint CreateIncludeVTable()
    {
        nint* methods = (nint*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(MetalDxcPreprocessor), 4 * sizeof(nint));
        methods[0] = (nint)(delegate* unmanaged<nint, Guid*, nint*, int>)&QueryIncludeHandler;
        methods[1] = methods[2] = (nint)(delegate* unmanaged<nint, uint>)&KeepIncludeHandler;
        methods[3] = (nint)(delegate* unmanaged<nint*, uint*, nint*, int>)&LoadInclude;
        return (nint)methods;
    }

    [UnmanagedCallersOnly]
    private static uint KeepIncludeHandler(nint _) => 1;

    [UnmanagedCallersOnly]
    private static int QueryIncludeHandler(nint instance, Guid* iid, nint* result)
    {
        *result = 0;
        if (*iid != Unknown && *iid != IncludeHandler)
            return NoInterface;
        *result = instance;
        return 0;
    }

    [UnmanagedCallersOnly]
    private static int LoadInclude(nint* instance, uint* fileName, nint* result)
    {
        *result = 0;
        IncludeContext context = null;
        try
        {
            context = (IncludeContext)GCHandle.FromIntPtr(instance[1]).Target;
            int length = 0;
            while (fileName[length] != 0)
                length++;
            string path = Encoding.UTF32.GetString((byte*)fileName, checked(length * sizeof(uint)));
            byte[] contents = context.Resolve(path);
            if (contents == null)
                return FileNotFound;

            fixed (byte* data = contents)
            {
                var createBlob = (delegate* unmanaged<nint, byte*, uint, uint, nint*, int>)Method(context.Utils, 6);
                return createBlob(context.Utils, data, (uint)contents.Length, Utf8, result);
            }
        }
        catch (Exception error)
        {
            // Managed failures must never cross DXC's native callback boundary.
            if (context != null)
                context.Error ??= error;
            return UnspecifiedFailure;
        }
    }
}
