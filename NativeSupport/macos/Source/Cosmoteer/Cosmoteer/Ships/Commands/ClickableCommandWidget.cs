using Halfling.Geometry;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// The base class for command widgets that can be clicked to perform an action.
/// </summary>
internal abstract class ClickableCommandWidget : CommandWidget
{
	/// <summary>
	/// Initializes a new ClickableCommandWidget.
	/// </summary>
	protected ClickableCommandWidget(CommandWidgetRules rules, Command command)
		: base(rules, command)
	{
	}

	/// <summary>
	/// Handles player input.
	/// </summary>
	/// <param name="replacementCommand">
	/// The current command will be passed in.
	/// If changed from the current command, that command will be replaced with the new command.
	/// If changed to null, the current command will be removed.
	/// </param>
	/// <returns>Whether this widget reacted to player input.</returns>
	public override bool Input(float pixelToWorldScale, Vector2 origin, Vector2 worldMouseLoc, ref Command? replacementCommand, bool alreadyReacted)
	{
		bool wasDown = IsMouseDown;
		bool ret = base.Input(pixelToWorldScale, origin, worldMouseLoc, ref replacementCommand, alreadyReacted);
		if (wasDown && !IsMouseDown && IsMouseOver)
		{
			OnClicked(ref replacementCommand);
		}
		return ret;
	}

	/// <summary>
	/// Called when this widget is clicked by the player.
	/// </summary>
	protected abstract void OnClicked(ref Command? replacementCommand);
}
