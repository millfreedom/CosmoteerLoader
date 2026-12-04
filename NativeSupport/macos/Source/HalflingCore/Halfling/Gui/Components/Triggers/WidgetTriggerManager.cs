using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Halfling.Gui.Components.Triggers;

/// <summary>
/// Stores a list of IWidgetTrigger objects that are cloned when the Widget is copied.
/// All of the triggers in a WidgetTriggerManager will be cloned when the CopySettingsFrom() method is called.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetTriggerManager : ICollection<IWidgetTrigger>, IEnumerable<IWidgetTrigger>, IEnumerable, IGenericSerializable, IGenericContentDeserializable
{
	private readonly Widget _widget;

	private readonly List<IWidgetTrigger> _triggers = new List<IWidgetTrigger>();

	/// <summary>
	/// Gets the number of triggers added to this WidgetTriggerManager.
	/// </summary>
	public int Count => _triggers.Count;

	/// <summary>
	/// Returns whether this collection is read-only.
	/// </summary>
	bool ICollection<IWidgetTrigger>.IsReadOnly => false;

	/// <summary>
	/// Creates a new WidgetTriggerManager for the specified Widget.
	/// </summary>
	public WidgetTriggerManager(Widget widget)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		_widget = widget;
	}

	/// <summary>
	/// Copies all of the triggers from the specified WidgetTriggerManager to this WidgetTriggerManager by first cloning the triggers.
	/// </summary>
	public void CopyTriggersFrom(WidgetTriggerManager other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		Clear();
		foreach (IWidgetTrigger trigger in other)
		{
			Add(trigger.Clone());
		}
	}

	/// <summary>
	/// Adds the specified trigger to this WidgetTriggerManager.
	/// </summary>
	public void Add(IWidgetTrigger trigger)
	{
		if (trigger == null)
		{
			throw new ArgumentNullException("trigger");
		}
		_triggers.Add(trigger);
		trigger.OnAttached(_widget);
	}

	/// <summary>
	/// Removes the specified trigger from this WidgetTriggerManager.
	/// </summary>
	public bool Remove(IWidgetTrigger trigger)
	{
		if (trigger == null)
		{
			throw new ArgumentNullException("trigger");
		}
		if (_triggers.Remove(trigger))
		{
			trigger.OnDetached(_widget);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes all of the triggers from this WidgetTriggerManager.
	/// </summary>
	public void Clear()
	{
		while (_triggers.Count > 0)
		{
			List<IWidgetTrigger> triggers = _triggers;
			IWidgetTrigger trigger = triggers[triggers.Count - 1];
			_triggers.RemoveAt(_triggers.Count - 1);
			trigger.OnDetached(_widget);
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the triggers in this WidgetTriggerManager.
	/// </summary>
	public IEnumerator<IWidgetTrigger> GetEnumerator()
	{
		return _triggers.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the triggers in this WidgetTriggerManager.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns whether this WidgetTriggerManager contains the specified trigger.
	/// </summary>
	public bool Contains(IWidgetTrigger trigger)
	{
		if (trigger == null)
		{
			throw new ArgumentNullException("trigger");
		}
		return _triggers.Contains(trigger);
	}

	/// <summary>
	/// Copies the triggers in this WidgetTriggerManager to the specified array.
	/// </summary>
	void ICollection<IWidgetTrigger>.CopyTo(IWidgetTrigger[] array, int arrayIndex)
	{
		_triggers.CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(this, typeof(ICollection<IWidgetTrigger>));
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		reader.ReadContent(this, typeof(ICollection<IWidgetTrigger>));
	}
}
