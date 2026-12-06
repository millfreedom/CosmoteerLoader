using System;
using System.Collections.Generic;
using System.Linq;
using Halfling.Geometry;
using Halfling.Graphics.Atlasing;
namespace Halfling.Graphics.Text.Mac;

internal sealed class MetalFont : Font
{
    private const FontStyle FaceStyles = FontStyle.Bold | FontStyle.Italic;
    private const FontStyle Decorations = FontStyle.Underline | FontStyle.Strikeout;

    private readonly record struct GlyphKey(char Character, int Pass, int PixelSize, FontStyle Style);
    private readonly record struct AtlasGlyph(Rect Uv, IntVector2 Size, GlyphPadding Padding);

    private sealed class FontSize : IDisposable
    {
        private readonly Dictionary<char, CoreTextFont.Glyph> _glyphs = new();
        internal readonly CoreTextFont.Face Face;
        internal readonly Dictionary<(char Left, char Right), int> Kerning = new();

        internal FontSize(CoreTextFont.Face face) => Face = face;

        internal CoreTextFont.Glyph GetGlyph(char character)
        {
            if (!_glyphs.TryGetValue(character, out var glyph))
            {
                glyph = CoreTextFont.FindGlyph(Face.Handle, character);
                _glyphs.Add(character, glyph);
            }
            return glyph;
        }

        public void Dispose()
        {
            foreach (var glyph in _glyphs.Values)
                if (glyph.OwnsFont)
                    CoreTextFont.Release(glyph.Font);
            CoreTextFont.Release(Face.Handle);
        }
    }

    private readonly object _sync = new();
    private readonly DynamicTextureAtlas<GlyphKey> _atlas;
    private readonly Dictionary<GlyphKey, AtlasGlyph> _glyphs = new();
    private readonly Dictionary<(int Size, FontStyle Style), FontSize> _sizes = new();
    private CoreTextFont.Template[] _templates;

    internal MetalFont(GraphicsManager graphics, string[] files)
    {
        _templates = CoreTextFont.Load(files);
        try
        {
            var atlasSize = IntVector2.Min(new IntVector2(4096, 4096), graphics.Capabilities.MaxTextureSize);
            _atlas = new DynamicTextureAtlas<GlyphKey>(graphics, atlasSize, 1, TextureSampleMode.Linear);
        }
        catch
        {
            ReleaseTemplates();
            throw;
        }
    }

    public override Texture Texture => _atlas.Texture;

    public override void PreloadCharacters(IEnumerable<char> chars, int pixelSize, FontStyle style)
    {
        ArgumentNullException.ThrowIfNull(chars);
        ValidateFont(pixelSize, style);
        char[] characters = chars.Distinct().ToArray();
        lock (_sync)
        {
            for (int pass = 0; pass < PassCount; pass++)
                foreach (char character in characters)
                    GetCharacterInfo(pass, character, out _, out _, out _, out _, pixelSize, style);

            foreach (char left in characters)
                foreach (char right in characters)
                    GetKerningValue(0, left, right, pixelSize, style);
            Texture.UploadHint();
        }
    }

    public override void GetCharacterInfo(int pass, char c, out Rect uvRect, out IntVector2 baseSize,
        out GlyphPadding effectPadding, out IntVector2 offset, int pixelSize = 16, FontStyle style = FontStyle.Regular)
    {
        ValidatePass(pass);
        ValidateFont(pixelSize, style);
        c = Normalize(c);
        int rasterSize = GetRasterSize(pixelSize);
        float scale = (float)pixelSize / rasterSize;

        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_templates == null, this);
            var key = new GlyphKey(c, pass, rasterSize, style);
            FontRenderPass renderPass = Passes.Count == 0 ? null : Passes[pass];
            if (!_glyphs.TryGetValue(key, out AtlasGlyph glyph))
            {
                glyph = AddToAtlas(key, renderPass);
                _glyphs.Add(key, glyph);
            }
            uvRect = glyph.Uv;
            baseSize = (IntVector2)((Vector2)glyph.Size * scale);
            effectPadding = glyph.Padding * scale;
            Vector2 passOffset = renderPass == null ? Vector2.Zero : renderPass.SizeRelativeOffset * pixelSize;
            offset = (IntVector2)passOffset;
        }
    }

    public override int GetKerningValue(int pass, char? c1, char c2, int pixelSize = 16, FontStyle style = FontStyle.Regular)
    {
        ValidatePass(pass);
        ValidateFont(pixelSize, style);
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_templates == null, this);
            if (!c1.HasValue || char.IsWhiteSpace(c1.Value) || char.IsWhiteSpace(c2))
                return 0;

            char left = GetWidthCharacter(Normalize(c1.Value));
            char right = GetWidthCharacter(Normalize(c2));
            if (char.IsWhiteSpace(left) || char.IsWhiteSpace(right))
                return 0;

            FontSize size = GetSize(pixelSize, style);
            if (!size.Kerning.TryGetValue((left, right), out int value))
            {
                CoreTextFont.Glyph first = size.GetGlyph(left);
                CoreTextFont.Glyph second = size.GetGlyph(right);
                if (first.Font == size.Face.Handle && second.Font == size.Face.Handle)
                {
                    double advance = CoreTextFont.PairAdvance(size.Face.Handle, left, right);
                    value = Round(advance - first.Advance - second.Advance);
                }
                size.Kerning.Add((left, right), value);
            }
            return value;
        }
    }

    public override int GetLineHeight(int pixelSize = 16, FontStyle style = FontStyle.Regular)
    {
        ValidateFont(pixelSize, style);
        lock (_sync)
            return GetSize(pixelSize, style).Face.LineHeight;
    }

    ~MetalFont() => Dispose(disposing: false);

    protected override void Dispose(bool disposing)
    {
        lock (_sync)
        {
            if (_templates == null)
                return;
            foreach (FontSize size in _sizes.Values)
                size.Dispose();
            _sizes.Clear();
            ReleaseTemplates();
        }

        if (disposing)
        {
            _atlas.Texture.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    private void ReleaseTemplates()
    {
        foreach (var template in _templates)
            CoreTextFont.Release(template.Handle);
        _templates = null;
    }

    private AtlasGlyph AddToAtlas(GlyphKey key, FontRenderPass renderPass)
    {
        FontSize nominal = GetSize(key.PixelSize, key.Style);
        int advance = GetAdvance(nominal, GetWidthCharacter(key.Character));
        IntVector2 size = new(advance, nominal.Face.LineHeight);

        int factor = AntialiasQuality;
        if (factor <= 0)
            throw new InvalidOperationException("Font antialiasing quality must be positive.");
        FontSize scaled = GetSize(checked(key.PixelSize * factor), key.Style);
        CoreTextFont.Glyph glyph = char.IsWhiteSpace(key.Character) || char.IsControl(key.Character)
            ? default
            : scaled.GetGlyph(key.Character);
        int baseline = nominal.Face.Baseline;
        GlyphPadding overhang = CalculateOverhang(glyph, scaled.Face, factor, size, baseline);

        var effects = new List<(IFontEffect Effect, GlyphPadding Padding)>();
        GlyphPadding effectPadding = GlyphPadding.Zero;
        if (renderPass != null)
        {
            foreach (IFontEffect effect in renderPass.Effects)
            {
                GlyphPadding padding = effect.GetExtraGlyphPadding(key.PixelSize);
                effects.Add((effect, padding));
                effectPadding += padding;
            }
        }

        GlyphPadding totalPadding = overhang + effectPadding;
        int width = Math.Max(checked(size.X + totalPadding.Left + totalPadding.Right), 1);
        int height = checked(size.Y + totalPadding.Top + totalPadding.Bottom);
        int scaledWidth = checked(width * factor);
        int scaledHeight = checked(height * factor);
        double glyphBaseline = (height - totalPadding.Top - baseline) * (double)factor;
        byte[] coverage = CoreTextFont.Rasterize(scaled.Face, glyph, scaledWidth, scaledHeight,
            totalPadding.Left * (double)factor, glyphBaseline, advance * (double)factor, key.Style,
            out int coverageStride);

        using var image = new TextureData(width, height);
        WriteCoverage(image, coverage, coverageStride, factor);
        var usedRect = overhang.ExtendRect(new IntRect(totalPadding.Left, totalPadding.Top, size.X, size.Y));
        foreach (var (effect, padding) in effects)
        {
            effect.ApplyEffect(image, key.PixelSize, usedRect, padding);
            usedRect = padding.ExtendRect(usedRect);
        }

        if (!_atlas.AddImage(key, image))
            throw new InvalidOperationException("The font atlas cannot fit another glyph.");
        return new AtlasGlyph(_atlas.GetUVRect(key), size, totalPadding);
    }

    private FontSize GetSize(int pixelSize, FontStyle style)
    {
        ObjectDisposedException.ThrowIf(_templates == null, this);
        var key = (pixelSize, style & FaceStyles);
        if (!_sizes.TryGetValue(key, out FontSize value))
        {
            value = new FontSize(CoreTextFont.Resize(_templates, pixelSize, key.Item2));
            _sizes.Add(key, value);
        }
        return value;
    }

    private char GetWidthCharacter(char character)
    {
        int remaining = ForceSameWidths.Count;
        while (ForceSameWidths.TryGetValue(character, out char next) && next != character)
        {
            if (remaining-- == 0)
                throw new InvalidOperationException("The font's forced-width mappings contain a cycle.");
            character = Normalize(next);
        }
        return character;
    }

    private static int GetAdvance(FontSize size, char character)
    {
        if (character == '\t')
            return 4 * Math.Max(1, Round(size.GetGlyph(' ').Advance));
        if (char.IsControl(character))
            return 0;
        return Math.Max(0, Round(size.GetGlyph(character).Advance));
    }

    private static GlyphPadding CalculateOverhang(CoreTextFont.Glyph glyph, CoreTextFont.Face face,
        int factor, IntVector2 size, int baseline)
    {
        if (glyph.Font == 0 || glyph.Bounds.Width == 0 || glyph.Bounds.Height == 0)
            return GlyphPadding.Zero;
        var bounds = glyph.Bounds;
        int top = (int)Math.Ceiling((bounds.Y + bounds.Height) / factor) - baseline;
        int bottom = (int)Math.Ceiling(-bounds.Y / factor) - (size.Y - baseline);
        int left = (int)Math.Ceiling(-bounds.X / factor);
        int right = (int)Math.Ceiling((bounds.X + bounds.Width + face.BoldOffset) / factor) - size.X;
        return new GlyphPadding(Math.Max(0, left), Math.Max(0, top), Math.Max(0, right), Math.Max(0, bottom));
    }

    private static void WriteCoverage(TextureData image, byte[] coverage, int stride, int factor)
    {
        int sampleCount = checked(factor * factor);
        for (int y = 0; y < image.PixelSize.Y; y++)
        {
            for (int x = 0; x < image.PixelSize.X; x++)
            {
                int total = 0;
                int start = y * factor * stride + x * factor;
                for (int sy = 0; sy < factor; sy++)
                    for (int sx = 0; sx < factor; sx++)
                        total += coverage[start + sy * stride + sx];
                image[x, y] = new IntColor(255, 255, 255, (byte)((total + sampleCount / 2) / sampleCount));
            }
        }
    }

    private void ValidatePass(int pass)
    {
        if ((uint)pass >= (uint)PassCount)
            throw new ArgumentOutOfRangeException(nameof(pass));
    }

    private int GetRasterSize(int pixelSize)
    {
        int maximum = MaxPixelSize;
        if (maximum <= 0)
            throw new InvalidOperationException("The font's maximum pixel size must be positive.");
        return Math.Min(pixelSize, maximum);
    }

    private static void ValidateFont(int pixelSize, FontStyle style)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelSize);
        if ((style & ~(FaceStyles | Decorations)) != 0)
            throw new ArgumentOutOfRangeException(nameof(style));
    }

    private static char Normalize(char character)
    {
        ReplaceProblematicChars(ref character);
        return char.IsSurrogate(character) ? '\ufffd' : character;
    }

    private static int Round(double value) => checked((int)Math.Round(value, MidpointRounding.AwayFromZero));
}
