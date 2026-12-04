namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Identifies how a spawned object will be searched for.
/// </summary>
internal enum SpawnedObjectSearchMode
{
	/// <summary>
	/// The first-spawned object with the matching tag will be found.
	/// </summary>
	First,
	/// <summary>
	/// The most-recently-spawned object with the matching tag will be found.
	/// </summary>
	Latest,
	/// <summary>
	/// The nearest object with the matching tag will be found.
	/// </summary>
	Nearest,
	/// <summary>
	/// A random object with the matching tag will be found.
	/// </summary>
	Random
}
