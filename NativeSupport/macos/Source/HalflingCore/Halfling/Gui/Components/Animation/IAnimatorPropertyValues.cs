namespace Halfling.Gui.Components.Animation;

/// <summary>
/// Exposes a method that allows a property value to be added to an animator.
/// </summary>
public interface IAnimatorPropertyValues
{
	/// <summary>
	/// Adds a property value of the specified weight to be animated with all the other properties.
	/// </summary>
	void AddValue(IAnimPropertyType propertyType, float value, float weight);
}
