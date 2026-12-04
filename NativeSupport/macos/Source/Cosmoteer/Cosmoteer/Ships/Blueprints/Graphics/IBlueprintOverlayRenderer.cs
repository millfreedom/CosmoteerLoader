using System;
using System.Collections.Generic;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// Stores state for and renders a blueprint-related overlay for <see cref="T:Cosmoteer.Ships.Blueprints.BlueprintPart" /> collections.
/// </summary>
internal interface IBlueprintOverlayRenderer : IDisposable
{
	/// <summary>
	/// Updates any state stored by the renderer.
	/// </summary>
	void RefreshData(Ship ship, IReadOnlyList<PartOverlayRenderData> parts, IBlueprintOverlaySettingsProvider settings, BlueprintOverlayFlags flags);

	/// <summary>
	/// Renders the parts of the overlay that should be drawn early.
	/// </summary>
	void DrawEarly(Ship ship, IBlueprintOverlaySettingsProvider settings);

	/// <summary>
	/// Renders the overlay.
	/// </summary>
	void Draw(Ship ship, IBlueprintOverlaySettingsProvider settings);

	/// <summary>
	/// Renders the parts of the overlay that should be drawn later.
	/// </summary>
	void DrawLate(Ship ship, IBlueprintOverlaySettingsProvider settings);

	/// <summary>
	/// Renders only the parts of the overlay that should unconditionally be drawn.
	/// </summary>
	/// <remarks>This method may be called in scenarios such as the cursor being over GUI, where some overlay drawing may be reduced.</remarks>
	void DrawLimited(Ship ship, IBlueprintOverlaySettingsProvider settings);
}
