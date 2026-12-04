using System;
using Cosmoteer.Simulation;

namespace Cosmoteer.Game.Gui.Developer;

internal abstract class BaseOverlayRenderer
{
	public SimRoot Sim => Game.Sim;

	public GameRoot Game { get; }

	public bool IsActive
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				if (value)
				{
					Sim.Overlays.DrawingCustomOverlays += OnDrawOverlays;
				}
				else
				{
					Sim.Overlays.DrawingCustomOverlays -= OnDrawOverlays;
				}
			}
		}
	}

	protected BaseOverlayRenderer(GameRoot game)
	{
		Game = game;
	}

	protected abstract void DrawOverlays();

	private void OnDrawOverlays(object? sender, EventArgs args)
	{
		DrawOverlays();
	}
}
