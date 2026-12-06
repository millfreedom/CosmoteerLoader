#nullable enable

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Halfling.Platforms.Mac;

internal static class MacSteamAppInfo
{
    internal const uint CosmoteerAppId = 799600;
    private const uint CacheMagic = 0x07564429;
    private const int HeaderSize = 16;
    private const int AppHeaderSize = 68;
    private const int HashSize = 20;
    private const byte ObjectType = 0;
    private const byte StringType = 1;
    private const byte EndType = 8;
    private const string WindowsSaveRoot = "WinSavedGames";
    private const string MacSaveRoot = "MacAppSupport";
    private const string MacOS = "MacOS";
    private const string RootOverridesKey = "rootoverrides";
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

    // A null result on success means the requested Cloud configuration is already present.
    internal static bool TryAddCosmoteerCloudRootOverride(byte[] input, out byte[]? patched, out string? error)
    {
        ArgumentNullException.ThrowIfNull(input);
        patched = null;
        error = null;
        try
        {
            patched = AddCosmoteerCloudRootOverride(input);
            return true;
        }
        catch (Exception exception) when (exception is InvalidDataException or DecoderFallbackException or OverflowException)
        {
            error = exception.Message;
            return false;
        }
    }

    private static byte[]? AddCosmoteerCloudRootOverride(byte[] input)
    {
        if (input.Length < HeaderSize || BinaryPrimitives.ReadUInt32LittleEndian(input) != CacheMagic)
            throw new InvalidDataException("Unsupported Steam appinfo cache version (expected v29).");
        if (BinaryPrimitives.ReadUInt32LittleEndian(input.AsSpan(4)) != 1)
            throw new InvalidDataException("Unsupported Steam appinfo cache universe.");

        long stringTableOffset = BinaryPrimitives.ReadInt64LittleEndian(input.AsSpan(8));
        if (stringTableOffset < HeaderSize + 4 || stringTableOffset > input.Length - 4)
            throw new InvalidDataException("Invalid Steam appinfo string table offset.");
        int stringTableStart = (int)stringTableOffset;
        (int appStart, int appEnd) = FindCosmoteerRecord(input, stringTableStart);
        int payloadStart = appStart + AppHeaderSize;
        ReadOnlySpan<byte> binaryHash = input.AsSpan(payloadStart - HashSize, HashSize);
        if (!binaryHash.SequenceEqual(SHA1.HashData(input.AsSpan(payloadStart, appEnd - payloadStart))))
            throw new InvalidDataException("The cached Cosmoteer record failed its binary SHA-1 integrity check.");

        List<string> keys = ReadStringTable(input, stringTableStart);
        int originalKeyCount = keys.Count;
        int offset = payloadStart;
        List<KeyValue> payload = ReadObject(input, ref offset, appEnd, keys, 0);
        if (offset != appEnd || payload.Count != 1)
            throw new InvalidDataException("Invalid cached Cosmoteer appinfo payload.");

        KeyValue appInfo = FindChild(payload, "appinfo")
            ?? throw new InvalidDataException("The cached Cosmoteer record has no appinfo object.");
        KeyValue ufs = appInfo.GetChild("ufs")
            ?? throw new InvalidDataException("The cached Cosmoteer record has no Steam Cloud configuration.");
        KeyValue? saveFiles = ufs.GetChild("savefiles");
        if (saveFiles == null || !HasWindowsSaveRules(saveFiles))
            throw new InvalidDataException("The cached Cosmoteer Steam Cloud configuration has no WinSavedGames rules.");

        KeyValue? overrides = ufs.GetChild(RootOverridesKey);
        if (overrides != null && HasMatchingOverride(overrides))
            return null;

        KeyValue parent = overrides ?? ufs;
        byte[] insertion = CreateOverride(keys, overrides);
        return InsertOverride(input, insertion, parent.EndOffset, appStart, appEnd, stringTableStart, keys, originalKeyCount);
    }

    private static (int Start, int End) FindCosmoteerRecord(byte[] input, int stringTableStart)
    {
        int offset = HeaderSize;
        int appStart = -1;
        int appEnd = -1;
        while (true)
        {
            int recordStart = offset;
            uint appId = ReadUInt32(input, ref offset, stringTableStart);
            if (appId == 0)
                break;

            uint size = ReadUInt32(input, ref offset, stringTableStart);
            if (size < AppHeaderSize - 8 || size > (uint)(stringTableStart - offset))
                throw new InvalidDataException("Invalid Steam appinfo record size.");
            offset += (int)size;

            if (appId != CosmoteerAppId)
                continue;
            if (appStart >= 0)
                throw new InvalidDataException("Steam appinfo contains duplicate Cosmoteer records.");
            appStart = recordStart;
            appEnd = offset;
        }

        if (offset != stringTableStart)
            throw new InvalidDataException("Invalid Steam appinfo record terminator.");
        if (appStart < 0)
            throw new InvalidDataException("Cosmoteer (799600) is missing from the Steam appinfo cache.");
        return (appStart, appEnd);
    }

    private static List<string> ReadStringTable(byte[] input, int start)
    {
        int offset = start;
        uint count = ReadUInt32(input, ref offset, input.Length);
        if (count > (uint)(input.Length - offset))
            throw new InvalidDataException("Invalid Steam appinfo string table count.");

        List<string> keys = new();
        for (int i = 0; i < count; i++)
            keys.Add(ReadString(input, ref offset, input.Length));
        if (offset != input.Length)
            throw new InvalidDataException("Unexpected data after the Steam appinfo string table.");
        return keys;
    }

    private static List<KeyValue> ReadObject(byte[] input, ref int offset, int limit, List<string> keys, int depth)
    {
        if (depth > 128)
            throw new InvalidDataException("The cached Cosmoteer appinfo payload exceeds the supported nesting depth.");

        List<KeyValue> result = new();
        while (offset < limit)
        {
            byte type = input[offset++];
            if (type == EndType)
                return result;

            uint keyIndex = ReadUInt32(input, ref offset, limit);
            if (keyIndex >= (uint)keys.Count)
                throw new InvalidDataException("Invalid key index in the cached Cosmoteer appinfo payload.");
            string key = keys[(int)keyIndex];

            switch (type)
            {
                case ObjectType:
                    List<KeyValue> children = ReadObject(input, ref offset, limit, keys, depth + 1);
                    result.Add(new KeyValue(key, Children: children, EndOffset: offset - 1));
                    break;
                case StringType:
                    result.Add(new KeyValue(key, ReadString(input, ref offset, limit)));
                    break;
                case 2: // Int32
                case 3: // Float32
                case 4: // Pointer
                case 6: // Color
                    ReadUInt32(input, ref offset, limit);
                    result.Add(new KeyValue(key));
                    break;
                case 7: // UInt64
                    if (limit - offset < 8)
                        throw new InvalidDataException("Truncated Steam appinfo integer.");
                    offset += 8;
                    result.Add(new KeyValue(key));
                    break;
                default:
                    throw new InvalidDataException($"Unsupported Steam appinfo key-value type ({type}) in the cached Cosmoteer record.");
            }
        }
        throw new InvalidDataException("Unterminated object in the cached Cosmoteer appinfo payload.");
    }

    private static bool HasWindowsSaveRules(KeyValue saveFiles)
    {
        foreach (KeyValue rule in saveFiles.GetChildren())
        {
            if (rule.Children != null && Matches(rule.GetString("root"), WindowsSaveRoot))
                return true;
        }
        return false;
    }

    private static bool HasMatchingOverride(KeyValue overrides)
    {
        bool matching = false;
        foreach (KeyValue rule in overrides.GetChildren())
        {
            if (rule.Children == null || !Matches(rule.GetString("root"), WindowsSaveRoot))
                continue;

            string? comparison = rule.GetString("oscompare");
            string? os = rule.GetString("os");
            if (!string.IsNullOrEmpty(os) && !Matches(os, MacOS) && comparison is "=" or null or "")
                continue;

            KeyValue? addPath = rule.GetChild("addpath");
            int standardFieldCount = addPath == null ? 4 : 5;
            if (matching || !Matches(os, MacOS) || comparison != "=" ||
                !Matches(rule.GetString("useinstead"), MacSaveRoot) ||
                (addPath != null && addPath.Value != "") || rule.GetChildren().Count != standardFieldCount)
            {
                throw new InvalidDataException("Cosmoteer already has a conflicting WinSavedGames Steam Cloud root override.");
            }
            matching = true;
        }
        return matching;
    }

    private static byte[] CreateOverride(List<string> keys, KeyValue? overrides)
    {
        HashSet<string> existingNames = new(StringComparer.OrdinalIgnoreCase);
        if (overrides != null)
        {
            foreach (KeyValue rule in overrides.GetChildren())
                existingNames.Add(rule.Name);
        }

        int index = 0;
        while (existingNames.Contains(index.ToString(CultureInfo.InvariantCulture)))
            index++;

        using MemoryStream buffer = new();
        using BinaryWriter writer = new(buffer);
        if (overrides == null)
            WriteKey(writer, keys, ObjectType, RootOverridesKey);

        WriteKey(writer, keys, ObjectType, index.ToString(CultureInfo.InvariantCulture));
        WriteString(writer, keys, "root", WindowsSaveRoot);
        WriteString(writer, keys, "os", MacOS);
        WriteString(writer, keys, "oscompare", "=");
        WriteString(writer, keys, "useinstead", MacSaveRoot);
        WriteString(writer, keys, "addpath", "");
        writer.Write(EndType);

        if (overrides == null)
            writer.Write(EndType);
        return buffer.ToArray();
    }

    private static byte[] InsertOverride(byte[] input, byte[] insertion, int position, int appStart, int appEnd,
        int stringTableStart, List<string> keys, int originalKeyCount)
    {
        int addedStringBytes = 0;
        for (int i = originalKeyCount; i < keys.Count; i++)
            addedStringBytes = checked(addedStringBytes + Utf8.GetByteCount(keys[i]) + 1);

        byte[] output = new byte[checked(input.Length + insertion.Length + addedStringBytes)];
        input.AsSpan(0, position).CopyTo(output);
        insertion.CopyTo(output.AsSpan(position));
        input.AsSpan(position).CopyTo(output.AsSpan(position + insertion.Length));

        int newStringTable = stringTableStart + insertion.Length;
        BinaryPrimitives.WriteInt64LittleEndian(output.AsSpan(8), newStringTable);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(appStart + 4), (uint)(appEnd - appStart - 8 + insertion.Length));
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(newStringTable), (uint)keys.Count);

        // The PICS hash identifies the server's text payload. The last hash covers only the cached binary payload.
        int payloadStart = appStart + AppHeaderSize;
        SHA1.HashData(output.AsSpan(payloadStart, appEnd + insertion.Length - payloadStart),
            output.AsSpan(payloadStart - HashSize, HashSize));

        int stringOffset = input.Length + insertion.Length;
        for (int i = originalKeyCount; i < keys.Count; i++)
        {
            stringOffset += Utf8.GetBytes(keys[i], output.AsSpan(stringOffset));
            output[stringOffset++] = 0;
        }
        return output;
    }

    private static uint ReadUInt32(byte[] input, ref int offset, int limit)
    {
        if (limit - offset < 4)
            throw new InvalidDataException("Truncated Steam appinfo integer.");
        uint value = BinaryPrimitives.ReadUInt32LittleEndian(input.AsSpan(offset));
        offset += 4;
        return value;
    }

    private static string ReadString(byte[] input, ref int offset, int limit)
    {
        int length = input.AsSpan(offset, limit - offset).IndexOf((byte)0);
        if (length < 0)
            throw new InvalidDataException("Unterminated Steam appinfo string.");
        string value = Utf8.GetString(input, offset, length);
        offset += length + 1;
        return value;
    }

    private static void WriteString(BinaryWriter writer, List<string> keys, string key, string value)
    {
        WriteKey(writer, keys, StringType, key);
        writer.Write(Utf8.GetBytes(value));
        writer.Write((byte)0);
    }

    private static void WriteKey(BinaryWriter writer, List<string> keys, byte type, string key)
    {
        int index = keys.IndexOf(key);
        if (index < 0)
        {
            index = keys.Count;
            keys.Add(key);
        }
        writer.Write(type);
        writer.Write(index);
    }

    private static bool Matches(string? actual, string expected) =>
        string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);

    private static KeyValue? FindChild(List<KeyValue> children, string name)
    {
        KeyValue? result = null;
        foreach (KeyValue child in children)
        {
            if (!Matches(child.Name, name))
                continue;
            if (result != null)
                throw new InvalidDataException($"Duplicate '{name}' key in the cached Cosmoteer Steam Cloud configuration.");
            result = child;
        }
        return result;
    }

    private sealed record KeyValue(string Name, string? Value = null, List<KeyValue>? Children = null, int EndOffset = -1)
    {
        internal List<KeyValue> GetChildren() => Children
            ?? throw new InvalidDataException($"Expected a '{Name}' object in the cached Cosmoteer Steam Cloud configuration.");

        internal KeyValue? GetChild(string name) => FindChild(GetChildren(), name);

        internal string? GetString(string name)
        {
            KeyValue? child = GetChild(name);
            if (child == null)
                return null;
            return child.Value
                ?? throw new InvalidDataException($"Expected a '{name}' string in the cached Cosmoteer Steam Cloud configuration.");
        }
    }
}
