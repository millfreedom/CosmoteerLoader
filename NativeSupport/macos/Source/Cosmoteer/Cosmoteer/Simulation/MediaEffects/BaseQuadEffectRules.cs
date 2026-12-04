using Cosmoteer.Data;
using Cosmoteer.Game;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects;

internal abstract class BaseQuadEffectRules : MediaEffectRules
{
	[Serialize(Optional = true)]
	public string? DebugName;

	[Serialize(AlternateAliases = new string[] { "BeamSprite" })]
	public ISprite Sprite;

	[Serialize]
	public ID<MediaEffectBucketsRules> Bucket;

	[Serialize(Optional = true)]
	public float FadeInTime;

	[Serialize(Optional = true)]
	public float HoldTime;

	[Serialize(Optional = true)]
	public float FadeOutTime;

	[Serialize(Optional = true)]
	public float MinIntensity;

	[Serialize(Optional = true)]
	public float? IntensitySmoothSpeed;

	[Serialize(Optional = true)]
	public bool IsFancy;

	[Serialize(Optional = true)]
	public bool IsSimple;

	[Serialize(Optional = true)]
	public bool IsLight;

	[Serialize(Optional = true)]
	public bool IsFancyLight;

	[Serialize(Optional = true)]
	public bool IsSimpleLight;

	[Serialize(Optional = true)]
	public bool IsSimpleOrSimpleLight;

	[Serialize(Optional = true)]
	public bool CaptureBackBuffer;

	[Serialize(Optional = true)]
	public bool HideWithUI;

	[Serialize(Optional = true)]
	public EffectFilter? Filter;

	public virtual bool IsIncompatibleWithSettings(SimRoot sim)
	{
		if (HideWithUI)
		{
			GameRoot? game = sim.Game;
			if (game == null || !game.Gui.RootWidget.SelfActive)
			{
				goto IL_0094;
			}
		}
		if ((Settings.FancyParticles || !IsFancy) && (!Settings.FancyParticles || !IsSimple) && (Settings.FancyLighting || !IsFancyLight) && (!Settings.FancyLighting || !IsSimpleLight) && (!Settings.FancyLighting || !Settings.FancyParticles || !IsSimpleOrSimpleLight))
		{
			if (IsLight)
			{
				return sim.Rendering.LightBuffer == null;
			}
			return false;
		}
		goto IL_0094;
		IL_0094:
		return true;
	}
}
