using System.Text;

namespace Halfling.Graphics.Mac;

internal static unsafe partial class MetalDxcPreprocessor
{
    internal static string DecodeLineDirectivePath(string path)
    {
        if (!path.Contains('\\'))
            return path;

        // DXC's preprocessed #line paths quote bytes, so decode escapes before decoding UTF-8.
        // For example, the two octal escapes in "\\303\\251" form one character.
        byte[] bytes = Encoding.UTF8.GetBytes(path);
        int output = 0;
        for (int input = 0; input < bytes.Length;)
        {
            byte value = bytes[input++];
            if (value != (byte)'\\' || input == bytes.Length)
            {
                bytes[output++] = value;
                continue;
            }

            byte escape = bytes[input++];
            if (IsOctalDigit(escape))
            {
                int decoded = escape - '0';
                for (int digits = 1; digits < 3 && input < bytes.Length && IsOctalDigit(bytes[input]); digits++)
                    decoded = decoded * 8 + bytes[input++] - '0';
                if (decoded is 0 or > byte.MaxValue)
                    return path;
                bytes[output++] = (byte)decoded;
                continue;
            }

            int escapedValue = escape switch
            {
                (byte)'\\' or (byte)'"' => escape,
                (byte)'n' => (byte)'\n',
                (byte)'r' => (byte)'\r',
                (byte)'t' => (byte)'\t',
                _ => -1,
            };
            if (escapedValue >= 0)
                bytes[output++] = (byte)escapedValue;
            else
            {
                bytes[output++] = (byte)'\\';
                bytes[output++] = escape;
            }
        }
        return Encoding.UTF8.GetString(bytes, 0, output);
    }

    private static bool IsOctalDigit(byte value) => value is >= (byte)'0' and <= (byte)'7';
}
