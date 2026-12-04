namespace Halfling.Random;

/// <summary>
/// Stores an object and its associated weight.
/// </summary>
public struct WeightedObject<TObject, TWeight>
{
	public TObject Object;

	public TWeight Weight;

	/// <summary>
	/// Initializes a new WeightedObject.
	/// </summary>
	public WeightedObject(TObject obj, TWeight weight)
	{
		Object = obj;
		Weight = weight;
	}
}
