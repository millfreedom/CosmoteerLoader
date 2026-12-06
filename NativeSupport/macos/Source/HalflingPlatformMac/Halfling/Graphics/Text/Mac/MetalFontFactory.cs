using System;
namespace Halfling.Graphics.Text.Mac;

internal sealed class MetalFontFactory : FontFactory
{
    private readonly GraphicsManager _graphics;

    internal MetalFontFactory(GraphicsManager graphics) =>
        _graphics = graphics ?? throw new ArgumentNullException(nameof(graphics));

    protected override Font LoadImpl(params string[] files) => new MetalFont(_graphics, files);

    protected override Font CreateGenericImpl() => new MetalFont(_graphics, files: null);
}
