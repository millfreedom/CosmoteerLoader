namespace Cosmoteer.Game.DebugTools;

/// <summary>
/// Base class for graphical simulation debug tools controlled by <see cref="T:Cosmoteer.Game.DebugTools.GameDebugTools" />.
/// </summary>
/// <remarks>
/// GUI resides within the debug menu at `Sim/Debug/[ToggleName]`.
/// </remarks>
internal abstract class DebugOverlay
{
	public bool Enabled;

	public abstract string ToggleName { get; }

	public abstract void DrawOverlay(GameDebugTools tools);
}
