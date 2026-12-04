using Halfling.Geometry;

namespace Halfling.Scene2D;

public delegate void SceneDrawCallback(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect, object? customData);
