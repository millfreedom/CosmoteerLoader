using Halfling.Geometry;

namespace Halfling.Graphics;

/// <summary>
/// A callback delegate that can be used to provide a custom texture-loading mechanism, such as to provide caching.
/// </summary>
public delegate TextureData? CustomTextureLoader(string filepath, PostProcessParams postProcessParams, out IntVector2 sourceSize);
