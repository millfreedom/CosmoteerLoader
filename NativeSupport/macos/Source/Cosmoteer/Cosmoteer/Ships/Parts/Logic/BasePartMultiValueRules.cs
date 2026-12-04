using System;
using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.BasePartMultiValue" /> derived components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.BasePartMultiValue" />)
/// </summary>
internal abstract class BasePartMultiValueRules : PartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>[]? Values;

	[Serialize(Optional = true)]
	[PortableHash]
	public BuffMultiProxyRules? ViaBuffs;

	[Serialize]
	[PortableHash]
	public MultiValueMode Mode;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Abs;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Negate;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Invert;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool OneOver;

	/// <summary>
	/// Whether/how each value should be rounded before combining.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public MidpointRounding? IndividualRounding;
}
