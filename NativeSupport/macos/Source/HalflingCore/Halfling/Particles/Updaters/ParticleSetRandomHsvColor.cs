using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Initializes the colors of particles.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "SetRandomHsvColor")]
public class ParticleSetRandomHsvColor : BaseParticleDataUpdater
{
	public override string TypeName => "Random HSV Color";

	/// <summary>
	/// Gets or sets the data that will store the particle colors.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Color (Out, Color)")]
	public ParticleDataID ColorOut { get; set; } = ParticleDataID.Allocate("color");

	/// <summary>
	/// Gets or sets the possible range of color hues.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Hue")]
	public Range<float> HueRange { get; set; } = new Range<float>(0f, 360f);

	/// <summary>
	/// Gets or sets the possible range of color saturations.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Saturation")]
	public Range<float> SaturationRange { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the possible range of color values.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Value")]
	public Range<float> ValueRange { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the possible range of color alpha values.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Alpha")]
	public Range<float> AlphaRange { get; set; } = 1f;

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
		Color* colorData = (Color*)state.GetParticleData(ColorOut, ParticleDataType.Color) + startIndex;
		for (int i = 0; i < count; i++)
		{
			float hue = rand.Single(HueRange);
			float sat = rand.Single(SaturationRange);
			float val = rand.Single(ValueRange);
			float alpha = rand.Single(AlphaRange);
			colorData[i] = Color.FromHSVA(hue, sat, val, alpha);
		}
	}
}
