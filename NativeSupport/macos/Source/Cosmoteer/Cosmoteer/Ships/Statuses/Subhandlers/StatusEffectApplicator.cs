using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Game;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

/// <summary>
/// Performs hit and media effects for status instances.
/// </summary>
internal class StatusEffectApplicator<TLocation> where TLocation : notnull
{
	private struct EffectData
	{
		public required IReadOnlyDictionary<BuffType, float>? Buffs;

		public required PopulateStatusDictionary? PopulateStatuses;

		public Vector2 FrameOfReference;

		public required Part? HitPart;

		public required Ship? SourceShip;

		public Direction DetWorldDirection;

		public Vector2 DetWorldLocation;

		public Vector2 WorldLocation;

		public Direction WorldDirection;

		public Vector2 LocalLocation;

		public Direction LocalDirection;
	}

	private delegate void PopulateStatusDictionary(Status<TLocation> status, Ship ship, Dictionary<StatusType, StatusLocationValueSource> statusDict);

	private Dictionary<Status<TLocation>, MultiMediaEffectNode>? _continuousEffects;

	public Ship Ship { get; }

	public IStatusEffectDataProvider<TLocation> EffectDataProvider { get; }

	public StatusType StatusType { get; }

	public StatusEffectApplicator(Ship ship, StatusType statusType, IStatusEffectDataProvider<TLocation> effectDataProvider)
	{
		Ship = ship;
		StatusType = statusType;
		EffectDataProvider = effectDataProvider;
	}

	/// <summary>
	/// Performs <paramref name="hitEffects" /> and <paramref name="mediaEffects" /> for a <paramref name="status" />, ignoring null values.
	/// </summary>
	/// <param name="isMediaContinuous">Whether <paramref name="mediaEffects" /> should be played continuously.</param>
	public void TryDoEffects(Status<TLocation> status, MultiHitEffectRules? hitEffects, MultiMediaEffectRules? mediaEffects, bool isMediaContinuous)
	{
		TryDoEffects(status, hitEffects, mediaEffects, isMediaContinuous, status.Value);
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Statuses.Subhandlers.StatusEffectApplicator`1.TryDoEffects(Cosmoteer.Ships.Statuses.Status{`0},Cosmoteer.Simulation.HitEffects.MultiHitEffectRules,Cosmoteer.Simulation.MediaEffects.MultiMediaEffectRules,System.Boolean)" />
	public void TryDoEffects(Status<TLocation> status, MultiHitEffectRules? hitEffects, MultiMediaEffectRules? mediaEffects, bool isMediaContinuous, float effectScale)
	{
		bool hitEffectsValid = hitEffects != null;
		bool mediaEffectsValid = mediaEffects != null;
		if (hitEffectsValid)
		{
			if (mediaEffectsValid)
			{
				DoEffects(status, hitEffects, mediaEffects, isMediaContinuous, effectScale);
			}
			else
			{
				DoEffects(status, hitEffects, effectScale);
			}
		}
		else if (mediaEffectsValid)
		{
			DoEffects(status, mediaEffects, isMediaContinuous);
		}
	}

	/// <summary>
	/// Performs <paramref name="hitEffects" /> for a <paramref name="status" />.
	/// </summary>
	public void DoEffects(Status<TLocation> status, MultiHitEffectRules hitEffects)
	{
		DoEffects(status, hitEffects, status.Value);
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Statuses.Subhandlers.StatusEffectApplicator`1.DoEffects(Cosmoteer.Ships.Statuses.Status{`0},Cosmoteer.Simulation.HitEffects.MultiHitEffectRules)" />
	public void DoEffects(Status<TLocation> status, MultiHitEffectRules hitEffects, float effectScale)
	{
		Ship.Sim.EnqueueDeterministic(Ship.UniqueID, hitEffects, SetupHitEffectParams(status, effectScale));
	}

	/// <summary>
	/// Plays <paramref name="mediaEffects" /> for a <paramref name="status" />.
	/// </summary>
	/// <param name="isMediaContinuous"><inheritdoc cref="M:Cosmoteer.Ships.Statuses.Subhandlers.StatusEffectApplicator`1.TryDoEffects(Cosmoteer.Ships.Statuses.Status{`0},Cosmoteer.Simulation.HitEffects.MultiHitEffectRules,Cosmoteer.Simulation.MediaEffects.MultiMediaEffectRules,System.Boolean)" /></param>
	public void DoEffects(Status<TLocation> status, MultiMediaEffectRules mediaEffects, bool isMediaContinuous)
	{
		if (isMediaContinuous)
		{
			Ship.Sim.EnqueueDeterministic(Ship.UniqueID, (status, mediaEffects), PlayContinuous);
		}
		else
		{
			Ship.Sim.EnqueueDeterministic(Ship.UniqueID, (status, mediaEffects), PlayOneShot);
		}
	}

	private void PlayOneShot(object? data)
	{
		(Status<TLocation>, MultiMediaEffectRules) parameters = Unsafe.Unbox<(Status<TLocation>, MultiMediaEffectRules)>(data);
		if (!parameters.Item1.IsDisposed)
		{
			MultiMediaEffectNode node = SetupMultiMedia(parameters.Item1, parameters.Item2);
			node.PlayOneShot();
		}
	}

	private void PlayContinuous(object? data)
	{
		(Status<TLocation>, MultiMediaEffectRules) parameters = Unsafe.Unbox<(Status<TLocation>, MultiMediaEffectRules)>(data);
		if (Ship.Sim == null)
		{
			return;
		}
		Dictionary<Status<TLocation>, MultiMediaEffectNode>? continuousEffects = _continuousEffects;
		if ((continuousEffects == null || !continuousEffects.ContainsKey(parameters.Item1)) && !parameters.Item1.IsDisposed)
		{
			MultiMediaEffectNode node = SetupMultiMedia(parameters.Item1, parameters.Item2);
			if (_continuousEffects == null)
			{
				_continuousEffects = new Dictionary<Status<TLocation>, MultiMediaEffectNode>();
			}
			_continuousEffects.Add(parameters.Item1, node);
			PlayMediaContinuous(parameters.Item1, node);
		}
	}

	/// <summary>
	/// Performs <paramref name="hitEffects" /> and <paramref name="mediaEffects" /> for a <paramref name="status" />.
	/// </summary>
	/// <param name="isMediaContinuous"><inheritdoc cref="M:Cosmoteer.Ships.Statuses.Subhandlers.StatusEffectApplicator`1.TryDoEffects(Cosmoteer.Ships.Statuses.Status{`0},Cosmoteer.Simulation.HitEffects.MultiHitEffectRules,Cosmoteer.Simulation.MediaEffects.MultiMediaEffectRules,System.Boolean)" /></param>
	public void DoEffects(Status<TLocation> status, MultiHitEffectRules hitEffects, MultiMediaEffectRules mediaEffects, bool isMediaContinuous)
	{
		DoEffects(status, hitEffects, mediaEffects, isMediaContinuous, status.Value);
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Statuses.Subhandlers.StatusEffectApplicator`1.DoEffects(Cosmoteer.Ships.Statuses.Status{`0},Cosmoteer.Simulation.HitEffects.MultiHitEffectRules,Cosmoteer.Simulation.MediaEffects.MultiMediaEffectRules,System.Boolean)" />
	public void DoEffects(Status<TLocation> status, MultiHitEffectRules hitEffects, MultiMediaEffectRules mediaEffects, bool isMediaContinuous, float effectScale)
	{
		EffectData effectData = GetEffectData(status);
		Ship.Sim.EnqueueDeterministic(Ship.UniqueID, hitEffects, SetupHitEffectParams(status, in effectData, effectScale));
		DoEffects(status, mediaEffects, isMediaContinuous);
	}

	/// <summary>
	/// Stops all continuous effects for a <paramref name="status" />.
	/// </summary>
	public void StopContinuousEffects(Status<TLocation> status, bool immediate)
	{
		if (_continuousEffects != null && _continuousEffects.Remove(status, out MultiMediaEffectNode mediaEffectNode))
		{
			Ship.Sim.EnqueueDeterministic(Ship.UniqueID, (mediaEffectNode, immediate), _StopMedia);
		}
		static void _StopMedia(object? dataObj)
		{
			(MultiMediaEffectNode, bool) data = Unsafe.Unbox<(MultiMediaEffectNode, bool)>(dataObj);
			data.Item1.EndContinuous(data.Item2);
		}
	}

	/// <summary>
	/// Stops all continuous effects for all statuses.
	/// </summary>
	public void StopAllContinuousEffects(bool immediate)
	{
		if (_continuousEffects == null)
		{
			return;
		}
		foreach (MultiMediaEffectNode mediaEffectNode in _continuousEffects.Values)
		{
			mediaEffectNode.EndContinuous(immediate);
		}
		_continuousEffects.Clear();
	}

	public void UpdateContinuousEffects()
	{
		if (_continuousEffects == null)
		{
			return;
		}
		foreach (var (status2, node) in _continuousEffects)
		{
			node.Parameters.Intensity = GetMediaIntensity(status2);
		}
	}

	private float GetMediaIntensity(Status<TLocation> status)
	{
		return StatusType.ConvertMediaIntensityValue(StatusType.UseDurationForMediaIntensity ? ((float)status.GetRemainingDuration(Ship.Sim.LogicalTime)) : status.Value, StatusType.MediaIntensityValueType);
	}

	private EffectData GetEffectData(Status<TLocation> status)
	{
		Vector2 deterministicWorldLocation = EffectDataProvider.GetDetWorldCenter(status, Ship);
		EffectData result = new EffectData
		{
			DetWorldLocation = deterministicWorldLocation,
			DetWorldDirection = EffectDataProvider.GetDetWorldDirection(status, Ship),
			WorldLocation = EffectDataProvider.GetWorldCenter(status, Ship),
			WorldDirection = EffectDataProvider.GetWorldDirection(status, Ship),
			LocalLocation = EffectDataProvider.GetLocalCenter(status.Location, Ship),
			LocalDirection = EffectDataProvider.GetLocalDirection(status.Location, Ship),
			HitPart = EffectDataProvider.GetHitPart(status, Ship),
			SourceShip = status.SourceShipID is ObjectID sourceShipID ? Ship.Sim?.Ships[sourceShipID] : null,
			Buffs = EffectDataProvider.GetBuffs(status, Ship),
			PopulateStatuses = EffectDataProvider.PopulateStatuses,
			FrameOfReference = Ship.Physics.Body.GetLinearVelocityFromWorldPoint(deterministicWorldLocation)
		};
		return result;
	}

	private HitEffectParams SetupHitEffectParams(Status<TLocation> status, float effectScale)
	{
		return SetupHitEffectParams(status, GetEffectData(status), effectScale);
	}

	private HitEffectParams SetupHitEffectParams(Status<TLocation> status, in EffectData data, float effectScale)
	{
		HitEffectParams ep = HitEffectParams.Alloc(Ship.Sim, data.DetWorldLocation, data.Buffs);
		data.PopulateStatuses?.Invoke(status, Ship, ep.Statuses);
		ep.SourceShip = data.SourceShip;
		ep.SourcePart = status.SourcePart;
		ep.SourcePlayerIndex = status.SourcePlayerIndex;
		object obj = Ship.Sim?.CurrentActionSourcePlayer;
		if (obj == null)
		{
			int? sourcePlayerIndex = status.SourcePlayerIndex;
			if (sourcePlayerIndex.HasValue)
			{
				int pi = sourcePlayerIndex.GetValueOrDefault();
				obj = new ActionSourcePlayer(pi, Ship.Sim?.LogicalTime);
			}
			else
			{
				obj = null;
			}
		}
		ep.CurrentActionSourcePlayer = (ActionSourcePlayer?)obj;
		ep.FrameOfReference = data.FrameOfReference;
		ep.WorldDirection = data.DetWorldDirection;
		ep.HitShip = Ship;
		ep.HitPart = data.HitPart;
		ep.EffectScale = effectScale;
		return ep;
	}

	private MultiMediaEffectNode SetupMultiMedia(Status<TLocation> status, MultiMediaEffectRules mediaEffects)
	{
		return SetupMultiMedia(status, mediaEffects, GetEffectData(status));
	}

	private MultiMediaEffectNode SetupMultiMedia(Status<TLocation> status, MultiMediaEffectRules mediaEffects, in EffectData data)
	{
		MultiMediaEffectNode fx = _GetEffectNode(in data);
		fx.Parameters.AddBuffs(data.Buffs);
		fx.Parameters.SourceShip = data.SourceShip;
		fx.Parameters.SourceLocation = data.WorldLocation;
		fx.Parameters.ShipSourceLocation = data.LocalLocation;
		fx.Parameters.HitShip = Ship;
		fx.Parameters.HitPart = data.HitPart;
		fx.Parameters.Intensity = GetMediaIntensity(status);
		fx.Parameters.FrameOfReference = data.FrameOfReference;
		fx.Parameters.WorldVelocity = data.FrameOfReference;
		fx.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.HitShip;
		return fx;
		MultiMediaEffectNode _GetEffectNode(in EffectData reference)
		{
			if (!StatusType.ParentMediaEffectsToShip)
			{
				return MultiMediaEffectNode.Alloc(mediaEffects, Ship.Sim, reference.WorldLocation, reference.WorldDirection, Ship.WorldUniformScale);
			}
			return MultiMediaEffectNode.Alloc(mediaEffects, Ship, reference.LocalLocation, reference.LocalDirection);
		}
	}

	private static void PlayMediaContinuous(Status<TLocation> status, MultiMediaEffectNode mediaEffectNode)
	{
		mediaEffectNode.PlayContinuous();
	}
}
