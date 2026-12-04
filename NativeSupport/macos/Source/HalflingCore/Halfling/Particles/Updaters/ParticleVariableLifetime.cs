using Halfling.Developer.Editing;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Reduces the energy of a particle over a lifetime and then removes the particle from the particle system.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "VariableLifetime")]
public class ParticleVariableLifetime : BaseParticleDataUpdater
{
	public override string TypeName => "Variable Lifetime";

	/// <summary>
	/// Gets or sets the data that stores the particle's energy.
	/// This data should be initialized to 1.0.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Life (In/Out, Float)")]
	public ParticleDataID LifeInOut { get; set; } = ParticleDataID.Allocate("life");

	/// <summary>
	/// Gets or sets the data that stores the particle's full lifetime.
	/// </summary>
	[Serialize(Optional = true, AlternateAliases = new string[] { "VariableLifetimeIn" })]
	[Editable(Name = "Lifetime (In, Float)")]
	public ParticleDataID LifetimeIn { get; set; } = ParticleDataID.Allocate("lifetime");

	/// <summary>
	/// Returns whether this IParticleDataUpdater can be called on multiple threads at once for the same particle system.
	/// The default is true.
	/// </summary>
	protected override bool AllowMultithreading()
	{
		return false;
	}

	/// <summary>
	/// Updates the data for a number of particles.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data to be updated.</param>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="rand">A thread-safe random number generator that can be used to generate random numbers as-needed.</param>
	protected unsafe override void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand)
	{
		float* lifeData = (float*)state.GetParticleData(LifeInOut, ParticleDataType.Float) + startIndex;
		float* lifetimeData = (float*)state.GetParticleData(LifetimeIn, ParticleDataType.Float) + startIndex;
		float? uniformDT = dt.UniformDT;
		if (uniformDT.HasValue)
		{
			float udt = uniformDT.GetValueOrDefault();
			int i = 0;
			while (i < count)
			{
				float lifetime = lifetimeData[i];
				float deltaEnergy = udt / lifetime;
				float life = lifeData[i];
				life += deltaEnergy;
				if (life >= 1f)
				{
					int j;
					for (j = i + 1; j < count && !(lifeData[j] + deltaEnergy < 1f); j++)
					{
					}
					int toDelete = j - i;
					state.DeleteParticles(i + startIndex, toDelete);
					count -= toDelete;
				}
				else
				{
					lifeData[i] = life;
					i++;
				}
			}
			return;
		}
		int i2 = 0;
		while (i2 < count)
		{
			float lifetime2 = lifetimeData[i2];
			float deltaEnergy2 = dt[i2] / lifetime2;
			float life2 = lifeData[i2];
			life2 += deltaEnergy2;
			if (life2 >= 1f)
			{
				int k;
				for (k = i2 + 1; k < count && !(lifeData[k] + deltaEnergy2 < 1f); k++)
				{
				}
				int toDelete2 = k - i2;
				state.DeleteParticles(i2 + startIndex, toDelete2);
				count -= toDelete2;
			}
			else
			{
				lifeData[i2] = life2;
				i2++;
			}
		}
	}
}
