using System;
using System.Collections;
using System.Collections.Generic;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Statuses;

internal interface IStatusLocationInfo : IConditionalValueSource<float>, IValueSource<float>, IEnumerable<IStatus>, IEnumerable
{
	StatusType StatusType { get; }

	int Count { get; }

	float CombinedValue { get; }

	float IValueSource<float>.Value => CombinedValue;

	bool IConditionalValueSource<float>.IsValueValid => Count > 0;

	event EventHandler<StatusLocationEventArgs> LocationPopulated;

	event EventHandler<StatusLocationEventArgs> LocationEmptied;

	event EventHandler<StatusLocationEventArgs> CombinedValueChanged;

	bool TryGetValueAt(IntVector2 cell, out float value);
}
