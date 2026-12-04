namespace Halfling.Network;

/// <summary>
/// Specifies the size in bits of the alias that will be used.
/// </summary>
public enum AliasSize
{
	/// <summary>
	/// Aliasing will be disabled.
	/// </summary>
	None,
	/// <summary>
	/// An 8-bit alias will be used, which allows for 255 total aliased objects.
	/// </summary>
	Bits8,
	/// <summary>
	/// A 16-bit alias will be used, which allows for 65,535 total aliased objects.
	/// </summary>
	Bits16,
	/// <summary>
	/// A 32-bit alias will be used, which allows for 4,294,967,295 total aliased objects.
	/// </summary>
	Bits32
}
