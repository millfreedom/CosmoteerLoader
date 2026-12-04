using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Bullets;

/// <summary>
/// Stores rules for a bullet armament.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletRules
{
	[Serialize]
	[PortableHash]
	public ID<BulletRules> ID;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BulletRules>[]? OtherIDs;

	[Serialize]
	[PortableHash]
	public ModifiableFloat Range;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat>? IdealRange;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat> IdealRadius = new Range<ModifiableFloat>(0f);

	[Serialize]
	[PortableHash]
	public Range<ModifiableFloat> Speed = null;

	[Serialize(Optional = true, Alias = "ReceivableBuffs")]
	[PortableHash]
	public HashSet<ID<BuffType>>? ReceivableBuffIDs;

	public readonly HashSet<BuffType>? ReceivableBuffs;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ForgetTarget;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RandomRotation;

	[PortableHash]
	public readonly List<BulletComponentRules> Components = new List<BulletComponentRules>();

	/// <summary>
	/// Reads a BulletRules object from a GenericSerialReader.
	/// </summary>
	[ObjectTextConstructor]
	private BulletRules(ObjectTextSerializer s, IOTNode node, ProgressTracker? pt)
	{
		s.ReflectiveRead(node, this, forceNoOption: false, pt);
		int dotIndex = ID.ToString().IndexOf('.');
		if (dotIndex < 1 || dotIndex >= ID.ToString().Length - 1)
		{
			throw new Exception($"Bullet ID '{ID}' must be in the form of 'author_name.bullet_name'.");
		}
		Dictionary<ID<BulletRules>, BulletRules> rulesById = SerialState.CurrentOperation.GetCustomObject<Dictionary<ID<BulletRules>, BulletRules>>();
		lock (rulesById)
		{
			if (rulesById.ContainsKey(ID))
			{
				throw new DeserializeException($"Duplicate bullet ID '{ID}'.");
			}
			rulesById.Add(ID, this);
			if (OtherIDs != null)
			{
				ID<BulletRules>[] otherIDs = OtherIDs;
				foreach (ID<BulletRules> id in otherIDs)
				{
					if (rulesById.ContainsKey(id))
					{
						throw new DeserializeException($"Duplicate bullet ID '{id}'.");
					}
					rulesById.Add(id, this);
				}
			}
		}
		SerialState.CurrentOperation.TrackObject(node, this, OTTrackingContext.CreateForCurrentSerialStateOperation());
		using SerialState state = SerialState.BeginOperation();
		if (!(node.FindAtPath("Components", state.GetOTContext(), out OTContext componentsContext) is OTGroupNode componentsNode))
		{
			throw new DeserializeException("Node at path " + node.PathAndPosWithFile + "/Components must be a group.");
		}
		foreach (var (componentNode, context) in componentsNode.GetChildrenWithContext(componentsContext))
		{
			if (!(componentNode is OTVoidNode))
			{
				state.SetOTContext(context);
				BulletComponentRules bcr = s.Read<BulletComponentRules>(componentNode);
				bcr.ID = new ID<BulletComponentRules>(componentNode.Name);
				Components.Add(bcr);
			}
		}
		HashSet<ID<BuffType>> receivableBuffIDs = ReceivableBuffIDs;
		if (receivableBuffIDs == null || receivableBuffIDs.Count <= 0)
		{
			return;
		}
		ReceivableBuffs = new HashSet<BuffType>();
		foreach (ID<BuffType> buffID in ReceivableBuffIDs)
		{
			ReceivableBuffs.Add(GameApp.Rules.Buffs[buffID]);
		}
	}

	/// <summary>
	/// Returns the ideal effective range of the emitted armament given the specified radius of its target.
	/// </summary>
	public float GetIdealRange<TStatusValue>(float targetRadius, in ValueModificationData<TStatusValue> data) where TStatusValue : IConditionalValueSource<float>
	{
		if (!IdealRange.HasValue)
		{
			return Range.GetValue(in data);
		}
		float t = Mathx.InverseLerp(IdealRadius.Min.GetValue(in data), IdealRadius.Max.GetValue(in data), targetRadius);
		return Mathx.Lerp(IdealRange.Value.Min.GetValue(in data), IdealRange.Value.Max.GetValue(in data), t);
	}
}
