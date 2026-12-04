using System;

namespace Halfling.Gui.Components.Hierarchy;

/// <summary>
/// Exposes events that are fired during different phases of each frame.
/// </summary>
public interface IFrameEvents
{
	/// <summary>
	/// Invoked immediately before the entire GUI is drawn to the screen.
	/// </summary>
	event EventHandler<EventArgs> BeforeFrameDraw;

	/// <summary>
	/// Invoked immediately after the BeforeFrameDraw event is invoked.
	/// </summary>
	event EventHandler<EventArgs> BeforeFrameDrawDescendants;

	/// <summary>
	/// Invoked immediately after the entire GUI is drawn to the screen.
	/// </summary>
	event EventHandler<EventArgs> AfterFrameDraw;

	/// <summary>
	/// Invoked immediately after the AfterFrameDraw event is invoked.
	/// </summary>
	event EventHandler<EventArgs> AfterFrameDrawDescendants;

	/// <summary>
	/// Invoked immediately before the entire GUI handles user input.
	/// </summary>
	event EventHandler<EventArgs> BeforeFrameInput;

	/// <summary>
	/// Invoked immediately after the BeforeFrameInput event.
	/// </summary>
	event EventHandler<EventArgs> BeforeFrameInputDescendants;

	/// <summary>
	/// Invoked immediately after the entire GUI handles user input.
	/// </summary>
	event EventHandler<EventArgs> AfterFrameInput;

	/// <summary>
	/// Invoked immediately after the AfterFrameInput event.
	/// </summary>
	event EventHandler<EventArgs> AfterFrameInputDescendants;
}
