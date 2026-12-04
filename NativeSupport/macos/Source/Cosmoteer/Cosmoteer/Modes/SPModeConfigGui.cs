using System;
using Cosmoteer.Game;
using Halfling.Gui;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Modes;

/// <summary>
/// The base class for GUIs that configure new single-player games for a particular game mode.
/// </summary>
internal abstract class SPModeConfigGui : LayoutBox
{
	/// <summary>
	/// Gets whether a new game can be started with the current settings.
	/// </summary>
	public virtual bool CanStartNewGame => true;

	/// <summary>
	/// Invoked when the CanStartNewGame property may have changed.
	/// </summary>
	public event EventHandler<EventArgs>? CanStartNewGameRefreshed;

	/// <summary>
	/// Initializes a new SPModeConfigGui.
	/// </summary>
	protected SPModeConfigGui()
	{
		NineSlice.Flags = NineSliceFlags.None;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
	}

	/// <summary>
	/// Creates and returns a new GameRoot using this mode and its current settings.
	/// </summary>
	public abstract GameRoot CreateGame();

	/// <summary>
	/// Wraps the specified Widget in a LayoutBox with a label of the specified text and size.
	/// </summary>
	/// <returns>The box containing the wrapped widget and its label.</returns>
	protected static LayoutBox WrapInLabeledBox(Widget toWrap, LayoutBox<Widget, Widget> parent, ITextProvider label, float labelWidthPercent)
	{
		LayoutBox wrapBox = new LayoutBox();
		wrapBox.Height = 32f;
		wrapBox.NineSlice.Flags = NineSliceFlags.None;
		wrapBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		parent.AddChild(wrapBox);
		Label lbl = new Label();
		lbl.PercentileWidth = labelWidthPercent;
		lbl.TextProvider = label;
		wrapBox.AddChild(lbl);
		toWrap.PercentileWidth = 100f - labelWidthPercent;
		wrapBox.AddChild(toWrap);
		return wrapBox;
	}

	/// <summary>
	/// Invokes the CanStartNewGameRefreshed event.
	/// </summary>
	protected void InvokeCanStartNewGameRefreshed()
	{
		CanStartNewGameRefreshed?.Invoke(this, EventArgs.Empty);
	}
}
