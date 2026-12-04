using Halfling.Geometry;

namespace Halfling.Gui;

/// <summary>
/// Given the specified UI mouse location, returns whether it should be considered "inside of" the specified widget.
/// </summary>
public delegate bool CustomShapeFunc(Widget widget, Vector2 uiMouseLoc);
