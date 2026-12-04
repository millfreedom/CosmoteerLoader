using Halfling.Input;

namespace Halfling.Gui.Components.Text;

/// <summary>
/// Exposes properties common to all text-edit widgets.
/// </summary>
public interface ITextEditProperties
{
	/// <summary>
	/// Gets or sets the maximum length of the text.
	/// </summary>
	int MaxTextLength { get; set; }

	/// <summary>
	/// Gets or sets the CharFilter used to filter out or modify unwanted typed characters.
	/// </summary>
	CharFilter? CharFilter { get; set; }
}
