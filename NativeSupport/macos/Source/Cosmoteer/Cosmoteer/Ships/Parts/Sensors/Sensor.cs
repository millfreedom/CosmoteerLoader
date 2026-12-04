using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Buffs;

namespace Cosmoteer.Ships.Parts.Sensors;

/// <summary>
/// A part component that increases the sight radius of its ship.
/// </summary>
internal class Sensor : OperationalPartComponent
{
	/// <summary>
	/// Contains methods of SensorManager that should only be called by Sensor.
	/// </summary>
	public interface ISensorManagerMembers
	{
		/// <summary>
		/// Should be called *ONLY BY* a Sensor when it becomes operational.
		/// </summary>
		void AddSensor(Sensor s);

		/// <summary>
		/// Should be called *ONLY BY* a Sensor when it becomes non-operational.
		/// </summary>
		void RemoveSensor(Sensor s);
	}

	/// <summary>
	/// Gets the rules for this Sensor.
	/// </summary>
	public new SensorRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<SensorRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new sensor component.
	/// </summary>
	public Sensor(SensorRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart2(Part part)
	{
		if (Rules.SightRadius.IsModifiable)
		{
			part.BuffAdded += OnBuffsChanged;
			part.BuffUpdated += OnBuffsChanged;
			part.BuffRemoved += OnBuffsChanged;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart2(Part part)
	{
		if (Rules.SightRadius.IsModifiable)
		{
			part.BuffAdded -= OnBuffsChanged;
			part.BuffUpdated -= OnBuffsChanged;
			part.BuffRemoved -= OnBuffsChanged;
		}
	}

	/// <summary>
	/// Called when any of the part's buffs has changed.
	/// </summary>
	private void OnBuffsChanged(BuffType buffType, float buffValue)
	{
		if (Rules.SightRadius.IsModifiedBy(buffType) && IsOperational)
		{
			Ship.Sensors.ClearCaches();
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected override void OnOperational()
	{
		((ISensorManagerMembers)Ship.Sensors).AddSensor(this);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected override void OnNonOperational()
	{
		((ISensorManagerMembers)Ship.Sensors).RemoveSensor(this);
	}
}
