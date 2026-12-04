using System.Collections.Generic;
using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Halfling.Particles;

/// <summary>
/// Defines the behavior of a particular kind of particle system.
/// This object can be shared amongst multiple particle system instances.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
[ReflectiveEditing(Explicit = true)]
public class ParticleSystemDef
{
	/// <summary>
	/// Gets or sets the number of particles that are spawned every second.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public float EmitPerSecond { get; set; }

	/// <summary>
	/// Gets or sets the number of particles that are spawned every time EmitOneShot() is called.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public int EmitPerOneShot { get; set; }

	/// <summary>
	/// Gets a modifiable list containing the objects used to initialize particle data.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	[Editable(ElementsPolymorphic = true)]
	public List<IParticleDataUpdater> Initializers { get; } = new List<IParticleDataUpdater>();

	/// <summary>
	/// Gets a modifiable list containing the objects used to update particle data.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	[Editable(ElementsPolymorphic = true)]
	public List<IParticleDataUpdater> Updaters { get; } = new List<IParticleDataUpdater>();

	/// <summary>
	/// Gets or sets the object that renders the actual particles.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Polymorphic = true, Nullable = true)]
	public IParticleRenderer? Renderer { get; set; }

	/// <summary>
	/// Gets or sets the material used to render the particles.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Polymorphic = true, Nullable = true)]
	public IMaterial? Material { get; set; }

	/// <summary>
	/// Gets or sets the method used to delete particles.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public ParticleDeleteMode DeleteMode { get; set; }

	/// <summary>
	/// Gets or sets the method used to compensate for FPS during emission.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public FpsCompensationMode FpsCompensation { get; set; }

	/// <summary>
	/// Gets or sets the strength of the FPS compensation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public float FpsCompensationStrength { get; set; } = 1f;

	/// <summary>
	/// Gets or sets whether the particle system will run on multiple threads.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool EnableMultithreading { get; set; }

	/// <summary>
	/// Gets or sets the initial number of particle that the particle system can store before needing to be resized.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public int InitCapacity { get; set; } = 256;
}
