using Halfling.Geometry;

namespace Halfling.Scene2D;

public delegate bool CustomRenderCuller(IRenderableSceneObject obj, Rect? bounds);
