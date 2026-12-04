namespace Halfling.Geometry;

/// <summary>
/// Invoked for each cell intersecting with a Segment.
/// </summary>
/// <param name="cell">The cell intersecting with a Segment.</param>
/// <param name="stop">Set to true to halt the raytrace algorithm.</param>
public delegate void RaytraceCallback(IntVector2 cell, ref bool stop);
