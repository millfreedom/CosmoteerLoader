using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Alternates outputting 2 Vector2 variables as it iterates over all of the particles.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "AlternatingConstVector2")]
internal class ParticleAlternatingConstVector2 : BaseParticleDataUpdater
{
	private static readonly ConditionalWeakTable<object, Wrapper<bool>> s_alternators = new ConditionalWeakTable<object, Wrapper<bool>>();

	public override string TypeName => "Alternating Const Vector2";

	/// <summary>
	/// Gets or sets the first Vector2 value.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "A (In, Vector2)")]
	public Vector2 Vector2A { get; set; }

	/// <summary>
	/// Gets or sets the second Vector2 value.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "B (In, Vector2)")]
	public Vector2 Vector2B { get; set; }

	/// <summary>
	/// Gets or sets the output Vector2.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Output (Out, Vector2)")]
	public ParticleDataID DataOut { get; set; } = ParticleDataID.Allocate("vector2");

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
		Vector2* outData = (Vector2*)state.GetParticleData(DataOut, ParticleDataType.Vector2) + startIndex;
		MediaEffectParams ep = DataStack.Get<MediaEffectParams>();
		object key = ((object)ep.HitPart) ?? ((object)this);
		Wrapper<bool> wrapper = s_alternators.GetValue(key, (object _) => new Wrapper<bool>(value: false));
		bool alt = wrapper.Value;
		for (int i = 0; i < count; i++)
		{
			outData[i] = (alt ? Vector2A : Vector2B);
			alt = !alt;
		}
		wrapper.Value = alt;
	}
}
