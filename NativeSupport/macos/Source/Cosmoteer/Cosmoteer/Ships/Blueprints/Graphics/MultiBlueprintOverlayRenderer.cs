using System;
using System.Collections.Generic;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// Renders multiple stateful blueprint overlays using an <see cref="T:Cosmoteer.Ships.Blueprints.Graphics.IBlueprintOverlayRenderer" /> collection.
/// </summary>
internal class MultiBlueprintOverlayRenderer : IDisposable
{
	private readonly List<IBlueprintOverlayRenderer> _renderers = new List<IBlueprintOverlayRenderer>();

	public IBlueprintOverlaySettingsProvider SettingsProvider { get; set; }

	public MultiBlueprintOverlayRenderer(IEnumerable<IBlueprintOverlayRenderer> renderers, IBlueprintOverlaySettingsProvider settingsProvider)
	{
		_renderers.AddRange(renderers);
		SettingsProvider = settingsProvider;
	}

	/// <summary>
	/// Updates any state stored by the contained overlays.
	/// </summary>
	public void RefreshData(Ship ship, IReadOnlyList<PartOverlayRenderData> parts, BlueprintOverlayFlags flags = (BlueprintOverlayFlags)0)
	{
		foreach (IBlueprintOverlayRenderer renderer in _renderers)
		{
			renderer.RefreshData(ship, parts, SettingsProvider, flags);
		}
	}

	/// <summary>
	/// Renders the parts of all contained overlays that should be drawn early. 
	/// </summary>
	public void DrawEarly(Ship ship)
	{
		foreach (IBlueprintOverlayRenderer renderer in _renderers)
		{
			renderer.DrawEarly(ship, SettingsProvider);
		}
	}

	/// <summary>
	/// Renders all contained overlays.
	/// </summary>
	public void Draw(Ship ship)
	{
		foreach (IBlueprintOverlayRenderer renderer in _renderers)
		{
			renderer.Draw(ship, SettingsProvider);
		}
	}

	/// <summary>
	/// Renders the parts of all contained overlays that should be drawn later. 
	/// </summary>
	public void DrawLate(Ship ship)
	{
		foreach (IBlueprintOverlayRenderer renderer in _renderers)
		{
			renderer.DrawLate(ship, SettingsProvider);
		}
	}

	/// <summary>
	/// Renders only the parts of all contained overlays that should unconditionally be drawn. 
	/// </summary>
	public void DrawLimited(Ship ship)
	{
		foreach (IBlueprintOverlayRenderer renderer in _renderers)
		{
			renderer.DrawLimited(ship, SettingsProvider);
		}
	}

	/// <summary>
	/// Renders all stages of all contained overlays.
	/// </summary>
	public void DrawAll(Ship ship)
	{
		DrawEarly(ship);
		Draw(ship);
		DrawLate(ship);
	}

	public void Dispose()
	{
		foreach (IBlueprintOverlayRenderer renderer in _renderers)
		{
			renderer.Dispose();
		}
	}
}
