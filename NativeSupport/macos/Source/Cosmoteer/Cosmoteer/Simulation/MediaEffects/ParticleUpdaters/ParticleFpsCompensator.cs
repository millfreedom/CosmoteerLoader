using System;
using System.Numerics;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Compensates a particle's spawn position for low frame rates.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "FpsCompensator")]
internal class ParticleFpsCompensator : BaseParticleDataUpdater
{
	/// <summary>
	/// Specifies what kind of particle compensation mode to use.
	/// </summary>
	public enum CompensationMode
	{
		/// <summary>
		/// The particle locations will be arranged uniformly based on velocity and emission rate.
		/// </summary>
		Uniform,
		/// <summary>
		/// The particle locations will be picked at random from within a range based on velocity and emission rate.
		/// </summary>
		Random
	}

	public override string TypeName => "FPS Compensator";

	/// <summary>
	/// Gets or sets the data that stores the particle's location.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Location (In/Out, Vector2)")]
	public ParticleDataID LocationInOut { get; set; } = ParticleDataID.Allocate("location");

	/// <summary>
	/// Gets or sets the data that stores the particle's velocity.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Velocity (In, Vector2)")]
	public ParticleDataID? VelocityIn { get; set; }

	/// <summary>
	/// Gets or sets the particle location compensation mode to use.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public CompensationMode Mode { get; set; }

	/// <summary>
	/// Gets or sets the strength of the FPS compensation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public float Strength { get; set; } = 1f;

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
		Vector2* locData = (Vector2*)state.GetParticleData(LocationInOut, ParticleDataType.Vector2) + startIndex;
		ParticleDataID? velocityIn = VelocityIn;
		if (velocityIn.HasValue)
		{
			ParticleDataID velInID = velocityIn.GetValueOrDefault();
			Vector2* velData = (Vector2*)state.GetParticleData(velInID, ParticleDataType.Vector2) + startIndex;
			switch (Mode)
			{
			case CompensationMode.Uniform:
			{
				ParticleEmitter.EmissionRateInfo rateInfo = DataStack.Get<ParticleEmitter.EmissionRateInfo>();
				for (int k = 0; k < count; k++)
				{
					float t3 = ((float)k + rateInfo.PartialAccumulatedParticle) / rateInfo.EmitPerSecond;
					locData[k] -= velData[k] * t3 * Strength;
				}
				break;
			}
			case CompensationMode.Random:
			{
				float? uniformDT = dt.UniformDT;
				if (uniformDT.HasValue)
				{
					float udt = uniformDT.GetValueOrDefault();
					for (int i = 0; i < count; i++)
					{
						float t = rand.Single(0f, udt);
						locData[i] -= velData[i] * t * Strength;
					}
				}
				else
				{
					for (int j = 0; j < count; j++)
					{
						float t2 = rand.Single(0f, dt[j]);
						locData[j] -= velData[j] * t2 * Strength;
					}
				}
				break;
			}
			default:
				throw new ArgumentOutOfRangeException();
			}
			return;
		}
		MediaEffectParams ep = DataStack.Get<MediaEffectParams>();
		Vector2 vel = ep.WorldVelocity;
		switch (Mode)
		{
		case CompensationMode.Uniform:
		{
			ParticleEmitter.EmissionRateInfo rateInfo2 = DataStack.Get<ParticleEmitter.EmissionRateInfo>();
			for (int n = 0; n < count; n++)
			{
				float t6 = ((float)n + rateInfo2.PartialAccumulatedParticle) / rateInfo2.EmitPerSecond;
				locData[n] -= vel * t6 * Strength;
			}
			break;
		}
		case CompensationMode.Random:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				for (int l = 0; l < count; l++)
				{
					float t4 = rand.Single(0f, udt2);
					locData[l] -= vel * t4 * Strength;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					float t5 = rand.Single(0f, dt[m]);
					locData[m] -= vel * t5 * Strength;
				}
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Returns whether this IParticleDataUpdater can be called on multiple threads at once for the same particle system.
	/// The default is true.
	/// </summary>
	protected override bool AllowMultithreading()
	{
		return false;
	}
}
