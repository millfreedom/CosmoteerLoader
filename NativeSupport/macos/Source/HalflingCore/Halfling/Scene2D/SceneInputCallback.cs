using Halfling.Geometry;

namespace Halfling.Scene2D;

public delegate void SceneInputCallback(Vector2 worldMouseLoc, SceneRoot root, object? customData);
