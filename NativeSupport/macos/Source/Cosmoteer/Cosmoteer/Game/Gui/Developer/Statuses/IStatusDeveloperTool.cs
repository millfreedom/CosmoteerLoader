using Halfling.Gui;

namespace Cosmoteer.Game.Gui.Developer.Statuses;

internal interface IStatusDeveloperTool
{
	ISelectionState ToolState { get; }

	Widget? ToolSettings { get; }
}
