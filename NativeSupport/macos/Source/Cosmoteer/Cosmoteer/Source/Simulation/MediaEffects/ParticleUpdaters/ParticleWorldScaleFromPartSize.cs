using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Source.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Sets a particle's initial scale to the size of a part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "WorldScaleFromPartSize")]
internal class ParticleWorldScaleFromPartSize : BaseParticleDataUpdater
{
	public override string TypeName => "World Scale From Part Size";

	/// <summary>
	/// Gets or sets the data that stores the particle's scale.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Scale (Out, Float)")]
	public ParticleDataID ScaleOut { get; set; } = ParticleDataID.Allocate("scale");

	/// <summary>
	/// Gets or sets the factor by which the intensity will be scaled.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Scale Factor")]
	public float ScaleFactor { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the amount by which the part's rect is inflated.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public float Inflate { get; set; }

	/// <summary>
	/// Gets or sets which type of part rect to use.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Rect Type")]
	public PartRectType RectType { get; set; }

	/// <summary>
	/// Gets or sets whether the smaller of the two part dimensions should be used instead of the larger.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Use Min Size Dimension")]
	public bool UseMinDimension { get; set; }

	/// <summary>
	/// Updates the data for a number of particles.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data to be updated.</param>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="startIndex">The index of the first particle to update.</param>
	/// <param name="count">The number of particles to update.</param>
	/// <param name="rand">A thread-safe random number generator that can be used to generate random numbers as-needed.</param>
	protected unsafe override void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand)
	{
		float* scaleOutData = (float*)state.GetParticleData(ScaleOut, ParticleDataType.Float) + startIndex;
		MediaEffectParams effectParams = DataStack.Get<MediaEffectParams>();
		Part part = effectParams.HitPart;
		IntVector2? intVector = part?.GetRect(RectType).Size;
		Vector2 size = (intVector.HasValue ? ((Vector2)intVector.GetValueOrDefault()) : new Vector2(2f, 2f));
		float s = (UseMinDimension ? Mathx.Min(size.X, size.Y) : Mathx.Max(size.X, size.Y));
		s *= ScaleFactor;
		s += Inflate;
		Ship ship = part?.Ship ?? effectParams.HitShip;
		if (ship != null)
		{
			s *= ship.WorldUniformScale;
		}
		for (int i = 0; i < count; i++)
		{
			scaleOutData[i] = s;
		}
	}
}
