using System;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Sets a particle's initial location to be inside a part's rect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "WorldLocationFromPartRect")]
internal class ParticleWorldLocationFromPartRect : BaseParticleDataUpdater
{
	public override string TypeName => "World Location From Part Rect";

	/// <summary>
	/// Gets or sets the data that stores the particle's location.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Location (Out, Vector2)")]
	public ParticleDataID LocationOut { get; set; } = ParticleDataID.Allocate("location");

	/// <summary>
	/// Gets or sets which type of part rect to use.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Rect Type")]
	public PartRectType RectType { get; set; }

	/// <summary>
	/// Gets or sets the amount by which the part's rect is inflated.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public float Inflate { get; set; }

	/// <summary>
	/// Gets or sets whether the particle locations should be restricted to the part's collision geometry.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool RestrictToPartColliders { get; set; }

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
		Vector2* locData = (Vector2*)state.GetParticleData(LocationOut, ParticleDataType.Vector2) + startIndex;
		MediaEffectParams effectParams = DataStack.Get<MediaEffectParams>();
		Part part = effectParams.HitPart;
		TempList<BaseCollider> colliders;
		if (part != null)
		{
			if (RestrictToPartColliders)
			{
				colliders = TempList<BaseCollider>.Alloc(BaseCollider.GetAllOnPart(part));
				try
				{
					Rect rect = ((Rect)part.GetRect(RectType)).Inflate(Inflate, Inflate);
					Ship ship = part.Ship ?? effectParams.HitShip ?? throw new Exception("Ship not available.");
					for (int i = 0; i < count; i++)
					{
						Vector2 loc;
						do
						{
							loc = rand.PointInside(rect);
						}
						while (!_CheckPoint(loc));
						locData[i] = ship.TransformPointToWorld(loc);
					}
					return;
				}
				finally
				{
					if (colliders != null)
					{
						((IDisposable)colliders).Dispose();
					}
				}
			}
			Ship ship2 = part.Ship ?? effectParams.HitShip ?? throw new Exception("Ship not available.");
			RotRect rotRect = ship2.TransformShapeToWorld(((RotRect)part.GetRect(RectType)).Inflate(Inflate, Inflate));
			for (int j = 0; j < count; j++)
			{
				locData[j] = rand.PointInside(rotRect);
			}
		}
		else
		{
			float size = 2f + Inflate;
			Rect rect2 = Rect.CenteredOn(in Vector2.Zero, new Vector2(size, size));
			for (int k = 0; k < count; k++)
			{
				locData[k] = rand.PointInside(rect2);
			}
		}
		bool _CheckPoint(Vector2 p)
		{
			if (part.Rules.GenerateRectCollider && ((Rect)part.GetRect(part.Rules.RectColliderRectType)).Contains(in p))
			{
				return true;
			}
			for (int l = 0; l < colliders.Count; l++)
			{
				if (colliders[l].ContainsPoint(p))
				{
					return true;
				}
			}
			return false;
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
