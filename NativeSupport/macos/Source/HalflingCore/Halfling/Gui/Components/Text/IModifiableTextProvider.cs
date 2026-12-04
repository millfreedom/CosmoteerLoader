namespace Halfling.Gui.Components.Text;

/// <summary>
/// Extends the ITextProvider interface by allowing the Text property to be set.
/// </summary>
public interface IModifiableTextProvider : ITextProvider
{
	/// <summary>
	/// Gets or sets the text.
	/// </summary>
	new string Text { get; set; }
}
