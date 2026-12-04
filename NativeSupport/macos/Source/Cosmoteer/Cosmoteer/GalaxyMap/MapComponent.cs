using System;
using Cosmoteer.Game;
using Halfling.Scene2D;

namespace Cosmoteer.GalaxyMap;

/// <summary>
/// The base class for map components that are permanently attached to the MapRoot.
/// </summary>
internal abstract class MapComponent : SceneComponent
{
	/// <summary>
	/// Gets the rules for the galaxy map.
	/// </summary>
	public MapRules Rules => GameApp.Rules.GalaxyMap;

	/// <summary>
	/// Gets the MapRoot to which this component is attached.
	/// </summary>
	public MapRoot Map { get; }

	/// <summary>
	/// Gets the GameRoot that owns the MapRoot.
	/// </summary>
	public GameRoot Game => Map.Game;

	/// <summary>
	/// Initializes a new MapComponent that attaches itself to the specified MapRoot.
	/// </summary>
	protected MapComponent(MapRoot map)
	{
		if (map == null)
		{
			throw new ArgumentNullException("map");
		}
		Map = map;
	}
}
