using Halfling.Geometry;
using Halfling.Graphics;

namespace Halfling.Gui.Components.Graphics;

/// <summary>
/// A callback delegate that should render whatever is required within the specified rect.
/// </summary>
/// <param name="pixelRect">The rect in pixel space in which to render.</param>
/// <param name="uiScreenRect">The rect in UI space in which to render.</param>
/// <param name="colorScale">The factor by which the color of the rendered graphics should be multiplied.</param>
public delegate void RenderCallback(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale);
