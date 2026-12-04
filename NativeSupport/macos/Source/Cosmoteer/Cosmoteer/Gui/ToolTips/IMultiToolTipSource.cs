using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.ToolTips;

namespace Cosmoteer.Gui.ToolTips;

/// <summary>
/// Provides the source text and position for tool tips, including optional text for a secondary tool tip.
/// </summary>
public interface IMultiToolTipSource : IToolTipSource
{
	/// <summary>
	/// Gets the optional ITextProvider object that provides the text to display on the secondary tool tip.
	/// </summary>
	ITextProvider? SecondaryTextProvider { get; }
}
