using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Builds its own custom Part Debugger GUI elements.
/// </summary>
public interface IDebugGuiProvider
{
	void DoDebugGui(QuickGui gui, string? prefix = null);
}
