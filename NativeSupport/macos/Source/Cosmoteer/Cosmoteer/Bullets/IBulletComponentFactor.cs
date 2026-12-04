namespace Cosmoteer.Bullets;

/// <summary>
/// Exposes a property that allows a bullet component's factor to be retrieved.
/// </summary>
internal interface IBulletComponentFactor
{
	/// <summary>
	/// Gets the factor provided by this bullet component.
	/// </summary>
	float Factor { get; }
}
