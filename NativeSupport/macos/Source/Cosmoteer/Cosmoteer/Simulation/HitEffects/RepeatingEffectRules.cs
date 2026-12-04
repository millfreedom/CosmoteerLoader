using System.Numerics;
using Cosmoteer.Ships;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Performs <see cref="F:Cosmoteer.Simulation.HitEffects.RepeatingEffectRules.HitEffects" /> a number of times, with an interval between each repetition.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Repeating")]
internal class RepeatingEffectRules : ResumableHitEffectRules<RepeatingEffectRules.ResumeData>
{
	[SerialDerivedType(TypeName = "RepeatingEffectResumeData")]
	public class ResumeData : EffectResumeData
	{
		public int RemainingCount;

		public Time Interval;

		public Time CurrentDelay;

		public Vector2 WorldPoint;

		public float BaseEffectScale;

		public ResumeData(HitEffectParams effectParams)
			: base(effectParams)
		{
		}
	}

	/// <summary>
	/// The hit effects to perform every repetition.
	/// </summary>
	[Serialize]
	[PortableHash]
	public MultiHitEffectRules? HitEffects;

	/// <summary>
	/// The media effects to play every repetition.
	/// </summary>
	[Serialize(Optional = true)]
	public MultiMediaEffectRules? MediaEffects;

	/// <summary>
	/// The period between one repetition and the next.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ModifiableTime Interval;

	/// <summary>
	/// The number of total repetition.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ModifiableInt Count;

	/// <summary>
	/// The delay before starting the first repetition.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime InitialDelay = 0f;

	/// <summary>
	/// Whether to end the repeating effect if the hit part is null or destroyed.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool RequireHitPart;

	/// <summary>
	/// The multiplier of effectScale over the duration of the repeat. Minimum on the first iteration to maximum on the last.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat> HitEffectsScaleOverIterations = new ModifiableFloat(1f);

	/// <summary>
	/// The exponent to which the normalised iteration progress value is raised, which is used to sample <see cref="F:Cosmoteer.Simulation.HitEffects.RepeatingEffectRules.HitEffectsScaleOverIterations" />.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float HitEffectsScaleOverIterationsExponent = 1f;

	public override void DoEffect(HitEffectParams effectParams)
	{
		if (!RequireHitPart || effectParams.HitPart?.Ship != null)
		{
			HitEffectParams clonedParams = HitEffectParams.AllocClone(effectParams);
			int targetCount = Count.GetValue(clonedParams);
			Time interval = Interval.GetValue(clonedParams);
			Time initialDelay = InitialDelay.GetValue(clonedParams);
			DoEffect(clonedParams, initialDelay, interval, targetCount, clonedParams.WorldPoint, clonedParams.EffectScale);
		}
	}

	public override void ResumeEffect(ResumeData data)
	{
		DoEffect(data.EffectParams, data.CurrentDelay, data.Interval, data.RemainingCount, data.WorldPoint, data.BaseEffectScale);
	}

	private async void DoEffect(HitEffectParams effectParams, Time initialDelay, Time interval, int targetCount, Vector2 worldPoint, float baseEffectScale)
	{
		HitEffectDelay hitEffectDelay;
		int iteration;
		using (effectParams.Retain())
		{
			hitEffectDelay = new HitEffectDelay();
			iteration = -1;
			using (effectParams.Sim.ResumableEffects.RegisterResumableEffect(this, _GetResumeData))
			{
				worldPoint = await hitEffectDelay.StartDelay(effectParams.Sim, initialDelay, worldPoint, effectParams.HitShip);
				for (iteration = 0; iteration < targetCount; iteration++)
				{
					if (RequireHitPart && effectParams.HitPart?.Ship == null)
					{
						break;
					}
					effectParams.EffectScale = CalculateEffectScale(effectParams, baseEffectScale, iteration, targetCount);
					HitEffects?.DoEffect(effectParams);
					PlayMediaEffects(effectParams);
					if (iteration < targetCount - 1)
					{
						worldPoint = await hitEffectDelay.StartDelay(effectParams.Sim, interval, worldPoint, effectParams.HitShip);
					}
				}
			}
		}
		ResumeData _GetResumeData()
		{
			return new ResumeData(effectParams)
			{
				CurrentDelay = hitEffectDelay.RemainingDelay,
				Interval = interval,
				RemainingCount = targetCount - iteration - 1,
				WorldPoint = hitEffectDelay.CurrentWorldPoint,
				BaseEffectScale = baseEffectScale
			};
		}
	}

	private float CalculateEffectScale(HitEffectParams ep, float baseEffectScale, int currentIteration, int targetIterations)
	{
		if (!HitEffectsScaleOverIterations.IsRanged)
		{
			return baseEffectScale * HitEffectsScaleOverIterations.Min.GetValue(ep);
		}
		float t = Mathx.Pow((float)currentIteration / (float)(targetIterations - 1), HitEffectsScaleOverIterationsExponent);
		return baseEffectScale * Mathx.Lerp(HitEffectsScaleOverIterations.Min.GetValue(ep), HitEffectsScaleOverIterations.Max.GetValue(ep), t);
	}

	private void PlayMediaEffects(HitEffectParams effectParams)
	{
		if (MediaEffects != null)
		{
			MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(MediaEffects, effectParams.Sim, effectParams.WorldPoint, effectParams.WorldDirection);
			fx.Parameters.AddBuffs(effectParams.Buffs);
			fx.Parameters.FrameOfReference = effectParams.HitShip?.Physics.Body?.GetLinearVelocityFromWorldPoint(effectParams.WorldPoint) ?? Vector2.Zero;
			fx.Parameters.WorldVelocity = fx.Parameters.FrameOfReference;
			fx.Parameters.Intensity = effectParams.EffectScale;
			fx.Parameters.HitShip = effectParams.HitShip;
			fx.Parameters.HitPart = effectParams.HitPart;
			fx.Parameters.HitShield = effectParams.HitShield;
			fx.Parameters.HitBullet = effectParams.HitBullet;
			fx.Parameters.HitCrew = effectParams.HitCrew;
			fx.Parameters.SourceShip = effectParams.SourceShip;
			fx.Parameters.TargetShip = effectParams.TargetShip;
			fx.Parameters.SourceBullet = effectParams.SourceBullet;
			fx.PlayOneShot();
		}
	}
}
