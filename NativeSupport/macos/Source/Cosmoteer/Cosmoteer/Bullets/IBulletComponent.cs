using Cosmoteer.Game.Multiplayer;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Bullets;

/// <summary>
/// The base interface that must be implemented by all bullet components.
/// </summary>
internal interface IBulletComponent
{
	/// <summary>
	/// Generates the integrity hash for this bullet component.
	/// </summary>
	void GetIntegrityHash(IntegrityHash iHash);

	/// <summary>
	/// Writes the state of this bullet component to the specified GenericSerialWriter.
	/// </summary>
	void WriteTo(GenericSerialWriter writer);

	/// <summary>
	/// Reads the state of this bullet component from the specified GenericSerialReader.
	/// </summary>
	void ReadFrom(GenericSerialReader reader);
}
