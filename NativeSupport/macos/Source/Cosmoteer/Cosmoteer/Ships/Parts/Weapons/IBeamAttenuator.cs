using Cosmoteer.Game;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Weapons;

internal interface IBeamAttenuator
{
	ObjectID UniqueID { get; }

	/// <summary>
	/// Returns the attenuated strength of a beam intersecting the attenuator.
	/// </summary>
	int AttenuateBeam(Segment beamSegment, int beamStrength);
}
