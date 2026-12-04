namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Contains extension methods for the Cosmoteer.Game.Multiplayer namespace.
/// </summary>
internal static class Extensions
{
	/// <summary>
	/// Adds the specified value to both displayed and confirmed values, returning the resulting MPValue.
	/// </summary>
	public static MPValue<int> Add(this MPValue<int> mpValue, int amount)
	{
		mpValue.Displayed += amount;
		mpValue.Confirmed += amount;
		return mpValue;
	}

	/// <summary>
	/// Subtracts the specified value from both displayed and confirmed values, returning the resulting MPValue.
	/// </summary>
	public static MPValue<int> Subtract(this MPValue<int> mpValue, int amount)
	{
		mpValue.Displayed -= amount;
		mpValue.Confirmed -= amount;
		return mpValue;
	}

	/// <summary>
	/// Adds the specified value to both displayed and confirmed values, returning the resulting MPValue.
	/// </summary>
	public static MPValue<float> Add(this MPValue<float> mpValue, float amount)
	{
		mpValue.Displayed += amount;
		mpValue.Confirmed += amount;
		return mpValue;
	}

	/// <summary>
	/// Subtracts the specified value from both displayed and confirmed values, returning the resulting MPValue.
	/// </summary>
	public static MPValue<float> Subtract(this MPValue<float> mpValue, float amount)
	{
		mpValue.Displayed -= amount;
		mpValue.Confirmed -= amount;
		return mpValue;
	}
}
