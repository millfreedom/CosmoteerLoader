using System;
using System.Collections.Generic;

namespace Halfling.ObjectText;

/// <summary>
/// Stores any context (such as inheritance) necessary to evaluate ObjectText paths and values.
/// </summary>
public class OTContext
{
	private readonly Dictionary<IOTNode, IOTNode> _inheritance;

	/// <summary>
	/// Invoked when a recorded inheritance has actually been used. (Not just recorded.)
	/// The first parameter is the parent; the second is the child.
	/// This will be invoked for any OTContext objects created from this one (after this event is subscribed) as well.
	/// </summary>
	public event Action<IOTNode, IOTNode>? InheritanceUsed;

	/// <summary>
	/// Creates a new OTContext object.
	/// </summary>
	public OTContext()
	{
		_inheritance = new Dictionary<IOTNode, IOTNode>();
	}

	/// <summary>
	/// Creates a new OTContext object containing the same initial context as the specified existing OTContext object.
	/// </summary>
	public OTContext(OTContext existing)
	{
		if (existing == null)
		{
			throw new ArgumentNullException("existing");
		}
		_inheritance = new Dictionary<IOTNode, IOTNode>(existing._inheritance);
		InheritanceUsed = existing.InheritanceUsed;
	}

	/// <summary>
	/// Returns the node that has been recorded as inheriting from the specified parent, if any.
	/// </summary>
	public IOTNode? GetInheritor(IOTNode parent, bool reportInheritanceUsed)
	{
		if (parent == null)
		{
			throw new ArgumentNullException("parent");
		}
		if (_inheritance.TryGetValue(parent, out IOTNode child) && reportInheritanceUsed)
		{
			InheritanceUsed?.Invoke(parent, child);
		}
		return child;
	}

	/// <summary>
	/// Records that the specified child inherits from the specified parent,
	/// outputting the resulting updated context as a new object. The current
	/// context will not be modified.
	/// </summary>
	public static void RecordInheritance(OTContext? currentContext, IOTNode parent, IOTNode child, out OTContext newContext)
	{
		if (parent == null)
		{
			throw new ArgumentNullException("parent");
		}
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		newContext = ((currentContext != null) ? new OTContext(currentContext) : new OTContext());
		newContext._inheritance[parent] = child;
	}

	/// <summary>
	/// Merges 'fromContext' into 'toContext', outputting the resulting updated context as a new object.
	/// The existing context objects will not be modified.
	/// </summary>
	public static void MergeContexts(OTContext? fromContext, OTContext? toContext, out OTContext? newContext)
	{
		if (fromContext == null || fromContext == toContext)
		{
			newContext = toContext;
			return;
		}
		if (toContext == null)
		{
			newContext = fromContext;
			return;
		}
		newContext = new OTContext(toContext);
		foreach (KeyValuePair<IOTNode, IOTNode> kvp in fromContext._inheritance)
		{
			newContext._inheritance[kvp.Key] = kvp.Value;
		}
		newContext.InheritanceUsed += fromContext.InheritanceUsed;
	}
}
