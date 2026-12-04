using System;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Status;

namespace Halfling.Gui.Components.Children;

/// <summary>
/// The base interface that must be implemented by a class to be a child of a GUI widget.
/// </summary>
public interface IChildWidget : IRectProvider
{
	/// <summary>
	/// Gets the object that contains the status of this widget.
	/// </summary>
	IWidgetStatus Status { get; }

	/// <summary>
	/// Gets the parent-relative rectangle position of this Widget in pixel coordinates.
	/// </summary>
	Rect LocalRect { get; }

	/// <summary>
	/// Gets whether this widget current has no transform changes.
	/// </summary>
	bool HasIdentityTransform { get; }

	/// <summary>
	/// Invoked when the value of the LocalRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> LocalRectChanged;

	/// <summary>
	/// Invoked when the location of the LocalRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> LocalRectLocationChanged;

	/// <summary>
	/// Invoked when the size of the LocalRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> LocalRectSizeChanged;

	/// <summary>
	/// Invoked when the HasIdentityTransform property has changed.
	/// </summary>
	event EventHandler<EventArgs> HasIdentityTransformChanged;

	/// <summary>
	/// Sets the current parent of this widget to the specified widget.
	/// If the parent is already set, then an exception will be thrown.
	/// </summary>
	void SetParent(IWidgetParent parent);

	/// <summary>
	/// Unsets the current parent of this widget.
	/// If this control has no parent, then an exception will be thrown.
	/// </summary>
	void UnsetParent();

	/// <summary>
	/// Recursively sets the root of this widget and all child widgets.
	/// </summary>
	void SetRootRecursive(IGuiRoot? root);

	/// <summary>
	/// Returns the render node used to render this widget. The reference
	/// returned must never change during the lifetime of the widget.
	/// </summary>
	IRenderTreeNode GetRenderNode();

	/// <summary>
	/// Called by the parent when the mouse cursor is within the boundaries of the OTParentNode.
	/// </summary>
	/// <param name="alreadyReacted">True if another child of the parent has already reacted to the event.</param>
	/// <returns>Whether this widget reacted to the event.</returns>
	bool OnMouseInParent(bool alreadyReacted);

	/// <summary>
	/// Called by the parent when the mouse cursor has left the boundaries of the OTParentNode.
	/// </summary>
	void OnMouseLeftParent();

	/// <summary>
	/// Called by the parent when the UI scale of the gui has changed.
	/// </summary>
	void OnUIScaleChanged(float newScale);

	/// <summary>
	/// Returns whether the Widget should still render even when it is deactivated.
	/// </summary>
	bool ShouldForceWidgetRenderingWhenInactive(bool recurseToChainedWidgets);
}
