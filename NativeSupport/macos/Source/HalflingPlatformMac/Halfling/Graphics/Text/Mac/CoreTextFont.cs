using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using Halfling.Platforms.Mac;

namespace Halfling.Graphics.Text.Mac;

internal static unsafe class CoreTextFont
{
    private const string CoreText = "/System/Library/Frameworks/CoreText.framework/CoreText";
    private const string Graphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string Foundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    private const uint SystemUiFont = 2;
    private const uint Italic = 1;
    private const uint Bold = 2;
    private const uint Horizontal = 1;
    private const uint AlphaOnly = 7;
    private const int SignedInt32 = 3;

    private static readonly nint TextLibrary = NativeLibrary.Load(CoreText);
    private static readonly nint FontAttribute = Attribute("kCTFontAttributeName");
    private static readonly nint LigatureAttribute = Attribute("kCTLigatureAttributeName");

    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Bounds(double X, double Y, double Width, double Height);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Point(double X, double Y);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Range(nint Location, nint Length);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Transform(double A, double B, double C, double D, double Tx, double Ty);

    internal readonly record struct Face(nint Handle, int LineHeight, int Baseline, double BoldOffset);
    internal readonly record struct Glyph(nint Font, ushort Index, double Advance, Bounds Bounds, bool OwnsFont);
    internal readonly record struct Template(nint Handle, uint Traits);

    internal static Template[] Load(string[] paths)
    {
        if (paths == null)
        {
            nint system = Require(CTFontCreateUIFontForLanguage(SystemUiFont, 12, 0), "get a system font");
            return [new Template(system, CTFontGetSymbolicTraits(system) & (Bold | Italic))];
        }

        var templates = new List<Template>();
        nint firstFamily = 0;
        try
        {
            foreach (string path in paths)
            {
                nint descriptors = ReadFontDescriptors(path);
                try
                {
                    for (nint i = 0; i < CFArrayGetCount(descriptors); i++)
                    {
                        nint font = Require(CTFontCreateWithFontDescriptor(CFArrayGetValueAtIndex(descriptors, i), 12, null),
                            "create a font from its file descriptor");
                        nint family = CTFontCopyFamilyName(font);
                        if (firstFamily != 0 && CFEqual(firstFamily, family) == 0)
                        {
                            Release(family);
                            Release(font);
                            continue;
                        }
                        if (firstFamily == 0)
                            firstFamily = family;
                        else
                            Release(family);
                        templates.Add(new Template(font, CTFontGetSymbolicTraits(font) & (Bold | Italic)));
                    }
                }
                finally
                {
                    Release(descriptors);
                }
            }
            return templates.ToArray();
        }
        catch
        {
            foreach (Template template in templates)
                Release(template.Handle);
            throw;
        }
        finally
        {
            Release(firstFamily);
        }
    }

    private static nint ReadFontDescriptors(string path)
    {
        string fullPath = MacAssetPaths.Resolve(Path.GetFullPath(path));
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("The font file does not exist.", fullPath);

        byte[] utf8 = Encoding.UTF8.GetBytes(fullPath);
        fixed (byte* bytes = utf8)
        {
            nint url = Require(CFURLCreateFromFileSystemRepresentation(0, bytes, utf8.Length, 0), "open a font file URL");
            try
            {
                nint descriptors = CTFontManagerCreateFontDescriptorsFromURL(url);
                if (descriptors != 0 && CFArrayGetCount(descriptors) != 0)
                    return descriptors;
                Release(descriptors);
                throw new InvalidDataException($"CoreText found no fonts in '{fullPath}'.");
            }
            finally
            {
                Release(url);
            }
        }
    }

    internal static Face Resize(Template[] templates, int pixelSize, FontStyle style)
    {
        uint wants = 0;
        if ((style & FontStyle.Bold) != 0)
            wants |= Bold;
        if ((style & FontStyle.Italic) != 0)
            wants |= Italic;

        // Choose supplied style files first. CoreText may otherwise synthesize a style
        // or find an installed font of the same family with different glyph coverage.
        Template template = templates[0];
        int closest = -1;
        foreach (Template candidate in templates)
        {
            if ((candidate.Traits & wants) != candidate.Traits)
                continue;
            int matches = BitOperations.PopCount(candidate.Traits);
            if (matches > closest)
            {
                template = candidate;
                closest = matches;
            }
        }

        nint font = Require(CTFontCreateCopyWithAttributes(template.Handle, pixelSize, null, 0), "resize a font");
        if (template.Traits != wants)
        {
            nint styled = CTFontCreateCopyWithSymbolicTraits(font, pixelSize, null, wants, Bold | Italic);
            if (styled != 0)
            {
                Release(font);
                font = styled;
            }
            else if (wants == (Italic | Bold))
            {
                // Keep whichever face the family has and synthesize the other trait below.
                font = TryApplyTrait(font, pixelSize, Bold);
                font = TryApplyTrait(font, pixelSize, Italic);
            }
        }

        uint missing = wants & ~CTFontGetSymbolicTraits(font);
        if ((missing & Italic) != 0)
        {
            Transform slant = new(1, 0, 0.213, 1, 0, 0);
            nint italic = CTFontCreateCopyWithAttributes(font, pixelSize, &slant, 0);
            Release(font);
            font = Require(italic, "apply the synthetic italic font transform");
        }

        double ascent = CTFontGetAscent(font);
        int baseline = (int)Math.Ceiling(ascent);
        int height = (int)Math.Ceiling(ascent + CTFontGetDescent(font) + Math.Max(0, CTFontGetLeading(font)));
        double boldOffset = (missing & Bold) != 0 ? pixelSize / 26.0 : 0;
        return new Face(font, Math.Max(1, height), baseline, boldOffset);
    }

    private static nint TryApplyTrait(nint font, int pixelSize, uint trait)
    {
        nint replacement = CTFontCreateCopyWithSymbolicTraits(font, pixelSize, null, trait, trait);
        if (replacement == 0)
            return font;
        Release(font);
        return replacement;
    }

    internal static Glyph FindGlyph(nint font, char character)
    {
        if (TryMap(font, character, out ushort glyph))
            return Describe(font, glyph, ownsFont: false);

        nint text = Require(CFStringCreateWithCharacters(0, &character, 1), "make a glyph lookup string");
        nint fallback;
        try
        {
            fallback = CTFontCreateForString(font, text, new Range(0, 1));
        }
        finally
        {
            Release(text);
        }

        if (fallback != 0 && TryMap(fallback, character, out glyph))
            return Describe(fallback, glyph, ownsFont: true);
        Release(fallback);

        if (!TryMap(font, '\ufffd', out glyph))
            TryMap(font, '?', out glyph);
        return Describe(font, glyph, ownsFont: false);
    }

    private static bool TryMap(nint font, char character, out ushort glyph)
    {
        ushort value = 0;
        bool mapped = CTFontGetGlyphsForCharacters(font, &character, &value, 1) != 0;
        glyph = value;
        return mapped && glyph != 0;
    }

    private static Glyph Describe(nint font, ushort glyph, bool ownsFont)
    {
        double advance = CTFontGetAdvancesForGlyphs(font, Horizontal, &glyph, 0, 1);
        Bounds bounds = CTFontGetBoundingRectsForGlyphs(font, Horizontal, &glyph, 0, 1);
        return new Glyph(font, glyph, advance, bounds, ownsFont);
    }

    internal static double PairAdvance(nint font, char left, char right)
    {
        char* pair = stackalloc char[] { left, right };
        nint text = Require(CFStringCreateWithCharacters(0, pair, 2), "make a kerning lookup string");
        nint attributed = 0;
        nint disabledLigatures = 0;
        nint line = 0;
        try
        {
            attributed = Require(CFAttributedStringCreateMutable(0, 0), "make an attributed string");
            CFAttributedStringReplaceString(attributed, new Range(0, 0), text);
            var range = new Range(0, 2);
            CFAttributedStringSetAttribute(attributed, range, FontAttribute, font);

            // Halfling draws one UTF-16 character at a time, so a pair's
            // width should account for kerning without enabling ligatures.
            int zero = 0;
            disabledLigatures = Require(CFNumberCreate(0, SignedInt32, &zero), "disable layout ligatures");
            CFAttributedStringSetAttribute(attributed, range, LigatureAttribute, disabledLigatures);
            line = Require(CTLineCreateWithAttributedString(attributed), "shape a kerning pair");
            return CTLineGetTypographicBounds(line, 0, 0, 0);
        }
        finally
        {
            Release(line);
            Release(disabledLigatures);
            Release(attributed);
            Release(text);
        }
    }

    internal static byte[] Rasterize(Face face, Glyph glyph, int width, int height, double x,
        double baseline, double advance, FontStyle style, out int stride)
    {
        stride = checked((width + 15) & ~15);
        var mask = new byte[checked(stride * height)];
        bool underline = (style & FontStyle.Underline) != 0;
        bool strikeout = (style & FontStyle.Strikeout) != 0;
        if (glyph.Font == 0 && !underline && !strikeout)
            return mask;

        fixed (byte* pixels = mask)
        {
            nint context = Require(CGBitmapContextCreate(pixels, (nuint)width, (nuint)height, 8,
                (nuint)stride, 0, AlphaOnly), "allocate a glyph alpha mask");
            try
            {
                CGContextSetShouldAntialias(context, 1);
                CGContextSetShouldSmoothFonts(context, 0);
                CGContextSetRGBFillColor(context, 1, 1, 1, 1);
                if (glyph.Font != 0)
                {
                    ushort index = glyph.Index;
                    var position = new Point(x, baseline);
                    CTFontDrawGlyphs(glyph.Font, &index, &position, 1, context);
                    if (face.BoldOffset != 0)
                    {
                        position = new Point(x + face.BoldOffset, baseline);
                        CTFontDrawGlyphs(glyph.Font, &index, &position, 1, context);
                    }
                }

                if (advance > 0)
                {
                    double thickness = Math.Max(1, CTFontGetUnderlineThickness(face.Handle));
                    if (underline)
                    {
                        double y = baseline + CTFontGetUnderlinePosition(face.Handle);
                        CGContextFillRect(context, new Bounds(x, y, advance, thickness));
                    }
                    if (strikeout)
                    {
                        double y = baseline + CTFontGetXHeight(face.Handle) / 2;
                        CGContextFillRect(context, new Bounds(x, y, advance, thickness));
                    }
                }
            }
            finally
            {
                CGContextRelease(context);
            }
        }
        return mask;
    }

    internal static void Release(nint value)
    {
        if (value != 0)
            CFRelease(value);
    }

    private static nint Require(nint value, string operation) => value != 0 ? value :
        throw new InvalidOperationException($"CoreText could not {operation}.");

    private static nint Attribute(string symbol) => Marshal.ReadIntPtr(NativeLibrary.GetExport(TextLibrary, symbol));

    [DllImport(Foundation)] private static extern nint CFURLCreateFromFileSystemRepresentation(
        nint allocator, byte* path, nint pathLength, byte isDirectory);
    [DllImport(Foundation)] private static extern nint CFArrayGetCount(nint array);
    [DllImport(Foundation)] private static extern nint CFArrayGetValueAtIndex(nint array, nint index);
    [DllImport(Foundation)] private static extern nint CFStringCreateWithCharacters(nint allocator, char* characters, nint length);
    [DllImport(Foundation)] private static extern nint CFAttributedStringCreateMutable(nint allocator, nint maxLength);
    [DllImport(Foundation)] private static extern void CFAttributedStringReplaceString(nint text, Range range, nint replacement);
    [DllImport(Foundation)] private static extern void CFAttributedStringSetAttribute(nint text, Range range, nint name, nint value);
    [DllImport(Foundation)] private static extern nint CFNumberCreate(nint allocator, nint type, void* value);
    [DllImport(Foundation)] private static extern byte CFEqual(nint left, nint right);
    [DllImport(Foundation)] private static extern void CFRelease(nint value);

    [DllImport(CoreText)] private static extern nint CTFontManagerCreateFontDescriptorsFromURL(nint url);
    [DllImport(CoreText)] private static extern nint CTFontCreateWithFontDescriptor(nint descriptor, double pixelSize, Transform* matrix);
    [DllImport(CoreText)] private static extern nint CTFontCreateUIFontForLanguage(uint type, double pixelSize, nint language);
    [DllImport(CoreText)] private static extern nint CTFontCreateCopyWithAttributes(nint font, double pixelSize, Transform* matrix, nint descriptor);
    [DllImport(CoreText)] private static extern nint CTFontCreateCopyWithSymbolicTraits(
        nint font, double pixelSize, Transform* matrix, uint value, uint mask);
    [DllImport(CoreText)] private static extern uint CTFontGetSymbolicTraits(nint font);
    [DllImport(CoreText)] private static extern nint CTFontCopyFamilyName(nint font);
    [DllImport(CoreText)] private static extern nint CTFontCreateForString(nint font, nint text, Range range);
    [DllImport(CoreText)] private static extern double CTFontGetAscent(nint font);
    [DllImport(CoreText)] private static extern double CTFontGetDescent(nint font);
    [DllImport(CoreText)] private static extern double CTFontGetLeading(nint font);
    [DllImport(CoreText)] private static extern double CTFontGetUnderlinePosition(nint font);
    [DllImport(CoreText)] private static extern double CTFontGetUnderlineThickness(nint font);
    [DllImport(CoreText)] private static extern double CTFontGetXHeight(nint font);
    [DllImport(CoreText)] private static extern byte CTFontGetGlyphsForCharacters(nint font, char* characters, ushort* glyphs, nint count);
    [DllImport(CoreText)] private static extern double CTFontGetAdvancesForGlyphs(nint font, uint orientation, ushort* glyphs, nint advances, nint count);
    [DllImport(CoreText)] private static extern Bounds CTFontGetBoundingRectsForGlyphs(nint font, uint orientation, ushort* glyphs, nint bounds, nint count);
    [DllImport(CoreText)] private static extern nint CTLineCreateWithAttributedString(nint text);
    [DllImport(CoreText)] private static extern double CTLineGetTypographicBounds(nint line, nint ascent, nint descent, nint leading);
    [DllImport(CoreText)] private static extern void CTFontDrawGlyphs(nint font, ushort* glyphs, Point* positions, nint count, nint context);

    [DllImport(Graphics)] private static extern nint CGBitmapContextCreate(
        byte* memory, nuint width, nuint height, nuint bitsPerComponent, nuint stride, nint colorSpace, uint bitmapInfo);
    [DllImport(Graphics)] private static extern void CGContextSetShouldAntialias(nint context, byte enabled);
    [DllImport(Graphics)] private static extern void CGContextSetShouldSmoothFonts(nint context, byte enabled);
    [DllImport(Graphics)] private static extern void CGContextSetRGBFillColor(nint context, double red, double green, double blue, double alpha);
    [DllImport(Graphics)] private static extern void CGContextFillRect(nint context, Bounds rect);
    [DllImport(Graphics)] private static extern void CGContextRelease(nint context);
}
