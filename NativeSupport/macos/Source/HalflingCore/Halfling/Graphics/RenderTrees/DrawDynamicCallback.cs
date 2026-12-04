namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// A delegate that will be called when it is time for a DelegatedRenderNode to be rendered.
/// </summary>
public delegate void DrawDynamicCallback(GraphicsManager gfx, Color vertexColorScale);
