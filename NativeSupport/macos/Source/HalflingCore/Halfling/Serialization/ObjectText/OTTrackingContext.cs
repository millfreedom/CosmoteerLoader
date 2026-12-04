using System;
using System.Collections.Generic;
using Halfling.ObjectText;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectText;

/// <summary>
/// Stores the context necessary to disambiguate tracked objects that are read from the same OTNode.
/// Automatically tracks any inheritance usages from an original context.
/// </summary>
public class OTTrackingContext : ITrackingContext
{
	private readonly OTContext _originalContext;

	private readonly Dictionary<IOTNode, IOTNode> _usedInheritances = new Dictionary<IOTNode, IOTNode>();

	/// <summary>
	/// Creates a new OTTrackingContext that tracks inheritance usages from the specified OTContext.
	/// </summary>
	public OTTrackingContext(OTContext originalContext)
	{
		if (originalContext == null)
		{
			throw new ArgumentNullException("originalContext");
		}
		_originalContext = originalContext;
		_originalContext.InheritanceUsed += OnInheritanceUsed;
	}

	/// <summary>
	/// Returns whether the specified context object matches this ITrackingContext such that its associated tracked object may be used for that context.
	/// </summary>
	public bool MatchesContext(object? context)
	{
		if (!(context is OTContext otc))
		{
			return _usedInheritances.Count == 0;
		}
		foreach (var (parent, child) in _usedInheritances)
		{
			if (otc.GetInheritor(parent, reportInheritanceUsed: false) != child)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Creates and returns a new OTTrackingContext using the current SerialState operation.
	/// </summary>
	public static OTTrackingContext CreateForCurrentSerialStateOperation()
	{
		SerialState state = SerialState.CurrentOperation;
		if (state == null)
		{
			throw new InvalidOperationException("No current SerialState operation in progress.");
		}
		OTContext curContext = state.GetOTContext();
		OTContext newContext = ((curContext != null) ? new OTContext(curContext) : new OTContext());
		state.SetOTContext(newContext);
		return new OTTrackingContext(newContext);
	}

	/// <summary>
	/// Called when an inheritance is used from the original OTContext or one of its derived contexts.
	/// </summary>
	private void OnInheritanceUsed(IOTNode parent, IOTNode child)
	{
		if (_originalContext.GetInheritor(parent, reportInheritanceUsed: false) == child)
		{
			_usedInheritances[parent] = child;
		}
	}
}
