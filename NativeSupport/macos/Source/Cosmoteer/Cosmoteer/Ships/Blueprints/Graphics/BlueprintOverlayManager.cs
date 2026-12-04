using System;
using System.Collections.Generic;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// Creates and populates <see cref="T:Cosmoteer.Ships.Blueprints.Graphics.MultiBlueprintOverlayRenderer" /> objects using a persistent collection of registered <see cref="T:Cosmoteer.Ships.Blueprints.Graphics.IBlueprintOverlayRenderer" /> factories.
/// </summary>
internal static class BlueprintOverlayManager
{
	private record struct OverlayRegistrationData(int SortOrder, Func<IBlueprintOverlayRenderer> Factory);

	private static readonly List<OverlayRegistrationData> s_registeredOverlays = new List<OverlayRegistrationData>();

	private static bool s_needsSorting;

	public static void RegisterOverlay(int overlaySortOrder, Func<IBlueprintOverlayRenderer> factory)
	{
		lock (s_registeredOverlays)
		{
			s_needsSorting = true;
			s_registeredOverlays.Add(new OverlayRegistrationData(overlaySortOrder, factory));
		}
	}

	public static MultiBlueprintOverlayRenderer CreateMultiRenderer(IBlueprintOverlaySettingsProvider settingsProvider)
	{
		return new MultiBlueprintOverlayRenderer(BuildOverlayRenderers(), settingsProvider);
	}

	private static IEnumerable<IBlueprintOverlayRenderer> BuildOverlayRenderers()
	{
		if (s_needsSorting)
		{
			s_registeredOverlays.Sort((OverlayRegistrationData a, OverlayRegistrationData b) => a.SortOrder.CompareTo(b.SortOrder));
			s_needsSorting = false;
		}
		foreach (OverlayRegistrationData s_registeredOverlay in s_registeredOverlays)
		{
			yield return s_registeredOverlay.Factory();
		}
	}
}
