namespace Halfling.Particles;

/// <summary>
/// Specifies what type of particle data is being stored.
/// </summary>
public enum ParticleDataType
{
	/// <summary>
	/// The data contains a single 4-byte float for each particle.
	/// This is binary-compatible with Angle.
	/// </summary>
	Float,
	/// <summary>
	/// The data contains a single 4-byte angle for each particle.
	/// This is binary-compatible with Float.
	/// </summary>
	Angle,
	/// <summary>
	/// The data contains two 4-byte floats for each particle, 8 bytes per particle total.
	/// </summary>
	Vector2,
	/// <summary>
	/// The data contains three 4-byte floats for each particle, 12 bytes per particle total.
	/// </summary>
	Vector3,
	/// <summary>
	/// The data contains four 4-byte floats for each particle, 16 bytes per particle.
	/// This is binary-compatible with Color.
	/// </summary>
	Vector4,
	/// <summary>
	/// The data contains four 4-byte floats for each particle, 16 bytes per particle.
	/// This is binary-compatible with Vector4.
	/// </summary>
	Color,
	/// <summary>
	/// The data contains a single 4-byte integer for each particle.
	/// </summary>
	Int,
	/// <summary>
	/// The data contains two 4-byte integers for each particle, 8 bytes per particle total.
	/// </summary>
	IntVector2,
	/// <summary>
	/// The data contains three 4-byte integers for each particle, 12 bytes per particle total.
	/// </summary>
	IntVector3,
	/// <summary>
	/// The data contains four 4-byte integers for each particle, 16 bytes per particle total.
	/// </summary>
	IntVector4
}
