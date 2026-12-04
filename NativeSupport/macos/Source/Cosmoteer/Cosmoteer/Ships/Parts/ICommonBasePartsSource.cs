using System;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts;

internal interface ICommonBasePartsSource<out TPart> where TPart : CommonBasePart
{
	TPart? this[IntVector2 cell, PartRectType rectToCheck = PartRectType.Normal] { get; }

	/// <summary>
	/// Invoked immediately after a part is added to this manager.
	/// </summary>
	event Action<TPart>? PartAdded;

	/// <summary>
	/// Invoked immediately after a part is removed from this manager.
	/// </summary>
	event Action<TPart>? PartRemoved;

	/// <summary>
	/// Invoked immediately after a part is added or removed from this manager.
	/// </summary>
	event EventHandler<EventArgs>? PartsChanged;
}
