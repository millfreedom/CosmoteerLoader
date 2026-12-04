namespace Halfling.Gui;

/// <summary>
/// Defines constants for the order of different types of callbacks.
/// </summary>
public static class GuiCallbackOrder
{
	public const int ClearInput = -100;

	public const int Default = 0;

	public const int AutoSize = 100;

	public const int Layout = 200;

	public const int ContentsBounds = 300;

	public const int ScrollBars = 400;

	public const int Animation = 500;

	public const int RefreshRendering = 600;

	public const int AnimationCallbacks = 700;

	public const int DeactivateRendering = 800;
}
