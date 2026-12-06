using System;
using System.Runtime.InteropServices;
using Halfling.Graphics.Mac;
using Metal.NET;

namespace Halfling.Platforms.Mac;

internal static unsafe class MacSystem
{
    private const string LibSystem = "/usr/lib/libSystem.B.dylib";
    private const string IOKit = "/System/Library/Frameworks/IOKit.framework/IOKit";
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const int DarwinUserTempDir = 65537; // _CS_DARWIN_USER_TEMP_DIR from <unistd.h>.
    private const int PathMax = 1024; // PATH_MAX from <sys/syslimits.h>.
    private const uint Utf8 = 0x08000100;
    private const uint SearchParents = 3;
    private const int Signed64 = 4;

    internal static string GetUserTemporaryDirectory()
    {
        byte* buffer = stackalloc byte[PathMax];
        nuint size = confstr(DarwinUserTempDir, buffer, PathMax);
        return size > 1 && size <= PathMax
            ? Marshal.PtrToStringUTF8((nint)buffer, (int)size - 1) : null;
    }

    internal static T? Query<T>(string name) where T : unmanaged
    {
        nuint size = (nuint)sizeof(T);
        T value = default;
        return sysctlbyname(name, &value, ref size, 0, 0) == 0 && size == (nuint)sizeof(T)
            ? value : null;
    }

    internal static string QueryString(string name)
    {
        nuint size = 0;
        if (sysctlbyname(name, null, ref size, 0, 0) != 0 || size == 0)
            return null;

        byte[] bytes = new byte[checked((int)size)];
        fixed (byte* buffer = bytes)
        {
            return sysctlbyname(name, buffer, ref size, 0, 0) == 0
                ? Marshal.PtrToStringUTF8((nint)buffer) : null;
        }
    }

    internal static string GetPlatformUuid()
    {
        nint matching = IOServiceMatching("IOPlatformExpertDevice");
        if (matching == 0)
            return null;

        uint device = IOServiceGetMatchingService(0, matching);
        if (device == 0)
            return null;
        try
        {
            nint key = CFStringCreateWithCString(0, "IOPlatformUUID", Utf8);
            if (key == 0)
                return null;
            try
            {
                nint uuid = IORegistryEntryCreateCFProperty(device, key, 0, 0);
                if (uuid == 0)
                    return null;
                try
                {
                    return ReadString(uuid);
                }
                finally { CFRelease(uuid); }
            }
            finally { CFRelease(key); }
        }
        finally { IOObjectRelease(device); }
    }

    internal static (string Name, ulong DedicatedMemory, string DriverVersion) GetGraphicsInfo()
    {
        using var pool = MetalNative.AutoreleasePool();
        using var device = MTLDevice.CreateSystemDefaultDevice();
        if (device.IsNull)
            return default;

        string name = device.Name.ToString();
        nint matching = IORegistryEntryIDMatching(device.RegistryID);
        uint service = matching == 0 ? 0 : IOServiceGetMatchingService(0, matching);
        if (service == 0)
            return (name, 0, null);

        try
        {
            ulong dedicatedMemory = device.HasUnifiedMemory ? 0 : GetDedicatedMemory(service);
            return (name, dedicatedMemory, GetDriverVersion(service));
        }
        finally { IOObjectRelease(service); }
    }

    private static ulong GetDedicatedMemory(uint service)
    {
        nint key = CFStringCreateWithCString(0, "VRAM,totalMB", Utf8);
        nint value = IORegistryEntrySearchCFProperty(service, "IOService", key, 0, SearchParents);
        CFRelease(key);
        if (value == 0)
            return 0;

        try
        {
            long megabytes;
            return CFGetTypeID(value) == CFNumberGetTypeID() &&
                CFNumberGetValue(value, Signed64, &megabytes) != 0 && megabytes > 0
                ? (ulong)megabytes * 1024 * 1024 : 0;
        }
        finally { CFRelease(value); }
    }

    private static string GetDriverVersion(uint service)
    {
        nint identifierKey = CFStringCreateWithCString(0, "CFBundleIdentifier", Utf8);
        nint identifier = IORegistryEntryCreateCFProperty(service, identifierKey, 0, 0);
        CFRelease(identifierKey);
        if (identifier == 0)
            return null;

        nint versionKey = CFStringCreateWithCString(0, "CFBundleVersion", Utf8);
        nint identifiers = CFArrayCreate(0, &identifier, 1, 0);
        nint keys = CFArrayCreate(0, &versionKey, 1, 0);
        try
        {
            nint loadedKexts = KextManagerCopyLoadedKextInfo(identifiers, keys);
            if (loadedKexts == 0)
                return null;

            try
            {
                nint driver = CFDictionaryGetValue(loadedKexts, identifier);
                return driver == 0 ? null : ReadString(CFDictionaryGetValue(driver, versionKey));
            }
            finally { CFRelease(loadedKexts); }
        }
        finally
        {
            CFRelease(keys);
            CFRelease(identifiers);
            CFRelease(versionKey);
            CFRelease(identifier);
        }
    }

    private static string ReadString(nint value)
    {
        byte* buffer = stackalloc byte[256];
        return value != 0 && CFGetTypeID(value) == CFStringGetTypeID() &&
            CFStringGetCString(value, buffer, 256, Utf8) != 0
            ? Marshal.PtrToStringUTF8((nint)buffer) : null;
    }

    [DllImport(LibSystem)]
    private static extern nuint confstr(int name, byte* buffer, nuint size);
    [DllImport(LibSystem)]
    private static extern int sysctlbyname(string name, void* value, ref nuint length, nint newValue, nuint newLength);
    [DllImport(IOKit)]
    private static extern nint IOServiceMatching(string name);
    [DllImport(IOKit)]
    private static extern nint IORegistryEntryIDMatching(ulong entryId);
    [DllImport(IOKit)]
    private static extern uint IOServiceGetMatchingService(uint mainPort, nint matching);
    [DllImport(IOKit)]
    private static extern nint IORegistryEntryCreateCFProperty(uint entry, nint key, nint allocator, uint options);
    [DllImport(IOKit)]
    private static extern nint IORegistryEntrySearchCFProperty(uint entry, string plane, nint key, nint allocator, uint options);
    [DllImport(IOKit)]
    private static extern int IOObjectRelease(uint entry);
    [DllImport(IOKit)]
    private static extern nint KextManagerCopyLoadedKextInfo(nint identifiers, nint keys);
    [DllImport(CoreFoundation)]
    private static extern nint CFStringCreateWithCString(nint allocator, string value, uint encoding);
    [DllImport(CoreFoundation)]
    private static extern byte CFStringGetCString(nint value, byte* buffer, nint length, uint encoding);
    [DllImport(CoreFoundation)]
    private static extern nuint CFGetTypeID(nint value);
    [DllImport(CoreFoundation)]
    private static extern nuint CFStringGetTypeID();
    [DllImport(CoreFoundation)]
    private static extern nuint CFNumberGetTypeID();
    [DllImport(CoreFoundation)]
    private static extern byte CFNumberGetValue(nint value, int type, long* result);
    [DllImport(CoreFoundation)]
    private static extern nint CFArrayCreate(nint allocator, nint* values, nint count, nint callbacks);
    [DllImport(CoreFoundation)]
    private static extern nint CFDictionaryGetValue(nint dictionary, nint key);
    [DllImport(CoreFoundation)]
    private static extern void CFRelease(nint value);
}
