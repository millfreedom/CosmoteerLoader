namespace Cosmoteer.Simulation;

/// <summary>
/// Specifies which part blueprints will be displayed.
/// </summary>
public enum BlueprintGraphicsMode
{
	/// <summary>
	/// The ship's entire blueprints will be displayed.
	/// </summary>
	Full,
	/// <summary>
	/// Only the blueprints for parts and doors that don't physically exist will be displayed.
	/// </summary>
	Delta
}
