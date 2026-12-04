using System.Numerics;
using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Outputs a color linearly-interpolated across an array of colors.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "ColorRamp")]
public class ParticleColorRamp : BaseParticleDataUpdater
{
	public override string TypeName => "Color Ramp";

	/// <summary>
	/// Gets or sets the data that stores the T values used for the lerp.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Lerp (In, Float)")]
	public ParticleDataID LerpIn { get; set; } = ParticleDataID.Allocate("t");

	/// <summary>
	/// Gets or sets the data that will received the lerped colors.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Color (Out)")]
	public ParticleDataID ColorOut { get; set; } = ParticleDataID.Allocate("color");

	/// <summary>
	/// Gets or sets whether the LerpIn value should be inverted.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool Invert { get; set; }

	/// <summary>
	/// Gets or sets the array of colors from which the output color will be interpolated.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public Color[] Colors { get; set; } = new Color[1] { Color.White };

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
		float* tData = (float*)state.GetParticleData(LerpIn, ParticleDataType.Float) + startIndex;
		Vector4* colorData = (Vector4*)state.GetParticleData(ColorOut, ParticleDataType.Color) + startIndex;
		fixed (Color* colors = Colors)
		{
			void* ptr = colors;
			Vector4* rampData = (Vector4*)ptr;
			if (Invert)
			{
				for (int i = 0; i < count; i++)
				{
					float t = 1f - tData[i];
					t *= (float)(Colors.Length - 1);
					int iLow = (int)t;
					int iHigh = iLow + 1;
					t -= (float)iLow;
					colorData[i] = rampData[iLow] * (1f - t) + rampData[iHigh] * t;
				}
			}
			else
			{
				for (int j = 0; j < count; j++)
				{
					float t2 = tData[j];
					t2 *= (float)(Colors.Length - 1);
					int iLow2 = (int)t2;
					int iHigh2 = iLow2 + 1;
					t2 -= (float)iLow2;
					colorData[j] = rampData[iLow2] * (1f - t2) + rampData[iHigh2] * t2;
				}
			}
		}
	}
}
