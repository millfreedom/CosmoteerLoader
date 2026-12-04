namespace Halfling.Gui.Components.ToolTips;

public interface IToolTipTextUpdater
{
	void UpdateToolTipText(IToolTipSource source);

	void ClearToolTipText();
}
