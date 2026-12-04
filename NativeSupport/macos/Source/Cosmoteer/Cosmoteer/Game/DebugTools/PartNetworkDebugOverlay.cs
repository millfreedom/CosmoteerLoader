using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Game.DebugTools;

internal class PartNetworkDebugOverlay : DebugOverlay
{
	public override string ToggleName => "PartNetwork";

	public override void DrawOverlay(GameDebugTools tools)
	{
		foreach (Part part in tools.Sim.PlayerInput.SelectedParts)
		{
			part.Ship.PartNetworks.DrawDebug(tools, part);
		}
	}
}
