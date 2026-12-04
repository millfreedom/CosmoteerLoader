using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Statuses;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "Buff")]
internal class BuffModifier : ValueModifier
{
	/// <summary>
	/// The ID of the <see cref="F:Cosmoteer.Ships.BuffModifier.BuffType" /> that the modifier uses.
	/// </summary>
	[Serialize(Alias = "BuffType")]
	[PortableHash]
	public ID<BuffType> BuffTypeID;

	public BuffType BuffType;

	public BuffModifier(ID<BuffType> buffTypeId)
	{
		BuffTypeID = buffTypeId;
		BuffType = GameApp.Rules.Buffs[BuffTypeID];
	}

	[ObjectTextConstructor]
	protected BuffModifier(ObjectTextSerializer serializer, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		serializer.ReflectiveRead(source, this, forceNoOption: false, progressTracker, member);
		BuffType = GameApp.Rules.Buffs[BuffTypeID];
	}

	public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
	{
		if (!TryGetBuffValue(in data, out var buffValue))
		{
			return value;
		}
		return GetValue(value, buffValue);
	}

	protected bool TryGetBuffValue<TStatus>(in ValueModificationData<TStatus> data, out float buffValue) where TStatus : IConditionalValueSource<float>
	{
		if (data.Buffs != null && data.Buffs.TryGetValue(BuffType, out buffValue))
		{
			return true;
		}
		buffValue = 0f;
		return false;
	}
}
