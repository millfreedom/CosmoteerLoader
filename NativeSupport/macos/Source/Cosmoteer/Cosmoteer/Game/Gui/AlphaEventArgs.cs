using System;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Contains information about an AlphaPicker event.
/// </summary>
internal class AlphaEventArgs : EventArgs
{
	/// <summary>
	/// Gets or sets the alpha that was selected before the user started adjusting it.
	/// Setting the property will override the InitAlpha in subsequent events.
	/// </summary>
	public float InitAlpha { get; set; }

	/// <summary>
	/// Gets the alpha that is now selected by the user.
	/// </summary>
	public float NewAlpha { get; }

	/// <summary>
	/// Creates a new AlphaEventArgs.
	/// </summary>
	public AlphaEventArgs(float initAlpha, float newAlpha)
	{
		InitAlpha = initAlpha;
		NewAlpha = newAlpha;
	}
}
