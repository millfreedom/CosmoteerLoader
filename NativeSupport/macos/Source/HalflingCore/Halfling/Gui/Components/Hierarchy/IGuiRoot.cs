using System;
using System.Collections.Generic;
using Halfling.Audio;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.DragAndDrop;
using Halfling.Input;
using Halfling.Windows;

namespace Halfling.Gui.Components.Hierarchy;

/// <summary>
/// The base interface for an object that sits at the root of a GUI.
/// </summary>
public interface IGuiRoot : IWidgetParent
{
	/// <summary>
	/// Gets the widget at the root of the GUI.
	/// </summary>
	IChildWidget? RootWidget { get; }

	/// <summary>
	/// Gets the mouse location in UI scaled space as of the last call to Input().
	/// </summary>
	Vector2 UIMouseLocation { get; }

	/// <summary>
	/// Gets or sets the cursor that should be displayed to the user, or null to display the default cursor.
	/// </summary>
	Cursor? Cursor { get; set; }

	/// <summary>
	/// Gets the number of pixels occupied by a single UI-relative distance unit.
	/// For example, a value of 1 means that 1 UI unit is equal to 1 pixel. A value of
	/// 2 means that 1 UI unit is equal to 2 pixels. A value of 0.5 means that 2 UI units
	/// are equal to 1 pixel.
	/// </summary>
	float UIScale { get; }

	/// <summary>
	/// Gets the number of UI-relative distance units occupied by a single pixel.
	/// For example, a value of 1 means that 1 UI unit is equal to 1 pixel. A value of
	/// 2 means that 2 UI units are equal to 1 pixel. A value of 0.5 means that 1 UI unit
	/// is equal to 2 pixels.
	/// </summary>
	float InverseUIScale { get; }

	/// <summary>
	/// Gets a Matrix that scales from UI to pixel coordinates.
	/// </summary>
	Matrix UIToPixelMatrix { get; }

	/// <summary>
	/// Gets a Matrix that scales from pixel coordinates to UI coordinates.
	/// </summary>
	Matrix PixelToUIMatrix { get; }

	/// <summary>
	/// Gets the default audio group to use when playing UI sounds for widgets of this GuiRoot that don't
	/// specify their own audio group. If null, then GuiRoot.GlobalDefaultAudioGroup will be used.
	/// </summary>
	AudioGroup? DefaultAudioGroup { get; }

	/// <summary>
	/// Gets or sets the IInputFilter object that will be used while this root is the top-level application state.
	/// </summary>
	IInputFilter? InputFilter { get; set; }

	/// <summary>
	/// Invoked when the global UI scale has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<float>> UIScaleChanged;

	/// <summary>
	/// Invoked when the user input has been processed and the output from the GUI is retrievable.
	/// Primarily used by the quick-mode GUI during the Output phase.
	/// </summary>
	event EventHandler<EventArgs> OutputRetrievable;

	/// <summary>
	/// Invoked when the user has started a drag-and-drop operation.
	/// </summary>
	event EventHandler<DragAndDropEventArgs> DragAndDropStarted;

	/// <summary>
	/// Invoked when the user has moved the mouse cursor during a drag-and-drop operation.
	/// </summary>
	event EventHandler<DragAndDropEventArgs> DragAndDropMoved;

	/// <summary>
	/// Invoked when the user has successfully drag-and-dropped onto another widget.
	/// </summary>
	event EventHandler<DragAndDropEventArgs> DragAndDropCompleted;

	/// <summary>
	/// Invoked when the user has canceled a drag-and-drop operation without actually dropping onto another widget.
	/// </summary>
	event EventHandler<DragAndDropEventArgs> DragAndDropCanceled;

	/// <summary>
	/// Invoked when a drag-and-drop operation has ended, regardless of whether it was completed or canceled.
	/// </summary>
	event EventHandler<DragAndDropEventArgs> DragAndDropEnded;

	/// <summary>
	/// Before the next draw operation, calls the specified callback delegate.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	void AddOneTimePreDrawCallback(GuiRootCallback callback, int callOrder = 0);

	/// <summary>
	/// Before the next input operation, calls the specified delegate.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	void AddOneTimePreInputCallback(GuiRootCallback callback, int callOrder = 0);

	/// <summary>
	/// Before the next input or draw operation, whichever comes first, calls the specified delegate.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	void AddOneTimePreInputOrDrawCallback(GuiRootCallback callback, int callOrder);

	/// <summary>
	/// Adds the specified drop target to the list of Widgets to be rendered over the root node.
	/// </summary>
	void AddDropTarget(IChildWidget dropTarget);

	/// <summary>
	/// Removes the specified drop target from the list of Widgets to be rendered over the root node.
	/// </summary>
	/// <returns>Whether the specified drop target existed in the list of drop targets and was removed.</returns>
	bool RemoveDropTarget(IChildWidget dropTarget);

	/// <summary>
	/// Transforms the specified coordinate from UI space to pixel space.
	/// </summary>
	float TransformToPixels(float ui);

	/// <summary>
	/// Transforms the specified vector from UI space to pixel space.
	/// </summary>
	Vector2 TransformToPixels(Vector2 uiVector);

	/// <summary>
	/// Transforms the specified vector from UI space to pixel space.
	/// </summary>
	Vector3 TransformToPixels(Vector3 uiVector);

	/// <summary>
	/// Transforms the specified rect from UI space to pixel space.
	/// </summary>
	Rect TransformToPixels(Rect uiRect);

	/// <summary>
	/// Transforms the specified quad from UI space to pixel space.
	/// </summary>
	Quad TransformToPixels(Quad uiQuad);

	/// <summary>
	/// Transforms the specified coordinate from pixel space to UI space.
	/// </summary>
	float TransformToUI(float pixel);

	/// <summary>
	/// Transforms the specified vector from pixel space to UI space.
	/// </summary>
	Vector2 TransformToUI(Vector2 pixelVector);

	/// <summary>
	/// Transforms the specified vector from pixel space to UI space.
	/// </summary>
	Vector3 TransformToUI(Vector3 pixelVector);

	/// <summary>
	/// Transforms the specified rect from pixel space to UI space.
	/// </summary>
	Rect TransformToUI(Rect pixelRect);

	/// <summary>
	/// Transforms the specified quad from pixel space to UI space.
	/// </summary>
	Quad TransformToUI(Quad pixelQuad);

	/// <summary>
	/// Returns all of the widgets underneath the specified UI-relative point.
	/// </summary>
	/// <param name="inputActiveOnly">If true, only those widgets that are input-active will be returned.</param>
	/// <param name="frontOccludesBack">If true, widgets will block other widgets underneath from being returned.</param>
	/// <param name="condition">If not null, only those widgets satisfying this condition will be returned.</param>
	IEnumerable<Widget> GetWidgetsUnderPoint(Vector2 uiPoint, bool inputActiveOnly = false, bool frontOccludesBack = false, Predicate<Widget>? condition = null);

	/// <summary>
	/// Should be called when the user has started a drag-and-drop operation.
	/// </summary>
	void OnDragAndDropStarted(Widget source, Widget? target, object? data);

	/// <summary>
	/// Should be called when the user has moved the mouse cursor during a drag-and-drop operation.
	/// </summary>
	void OnDragAndDropMoved(Widget source, Widget? target, object? data);

	/// <summary>
	/// Should be called when the user has successfully drag-and-dropped onto another widget.
	/// </summary>
	void OnDragAndDropCompleted(Widget source, Widget target, object? data);

	/// <summary>
	/// Should be called when the user has canceled a drag-and-drop operation without actually dropping onto another widget.
	/// </summary>
	void OnDragAndDropCanceled(Widget source, object? data);

	/// <summary>
	/// Should be called when a drag-and-drop operation has ended, regardless of whether it was completed or canceled.
	/// </summary>
	void OnDragAndDropEnded(Widget source, Widget? target, object? data);
}
