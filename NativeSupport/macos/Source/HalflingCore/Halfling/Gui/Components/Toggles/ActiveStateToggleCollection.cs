using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// Automatically sets the active states of components according to an IToggle object.
/// </summary>
public class ActiveStateToggleCollection : IDictionary<IActiveStateToggled, IToggle>, ICollection<KeyValuePair<IActiveStateToggled, IToggle>>, IEnumerable<KeyValuePair<IActiveStateToggled, IToggle>>, IEnumerable
{
	/// <summary>
	/// Wraps an IToggle object with its callback.
	/// </summary>
	private class ToggleWithCallback
	{
		public readonly IToggle Toggle;

		public readonly EventHandler<EventArgs> Callback;

		public ToggleWithCallback(IToggle toggle, EventHandler<EventArgs> callback)
		{
			Toggle = toggle;
			Callback = callback;
		}
	}

	/// <summary>
	/// Provides a read-only view of the objects in an ActiveStateToggleCollection collection.
	/// </summary>
	public class ObjectCollection : ICollection<IActiveStateToggled>, IEnumerable<IActiveStateToggled>, IEnumerable
	{
		private readonly ActiveStateToggleCollection _wct;

		/// <summary>
		/// Gets the number of object in the ActiveStateToggleCollection collection.
		/// </summary>
		public int Count => _wct.Count;

		/// <summary>
		/// Returns whether this collection is read-only.
		/// </summary>
		bool ICollection<IActiveStateToggled>.IsReadOnly => true;

		/// <summary>
		/// Creates a new ObjectCollection that provides a read-only view of the objects in the specified ActiveStateToggleCollection collection.
		/// </summary>
		public ObjectCollection(ActiveStateToggleCollection wct)
		{
			if (wct == null)
			{
				throw new ArgumentNullException("wct");
			}
			_wct = wct;
		}

		/// <summary>
		/// Returns whether the ActiveStateToggleCollection collection contains the specified object.
		/// </summary>
		public bool Contains(IActiveStateToggled obj)
		{
			return _wct.ContainsObject(obj);
		}

		/// <summary>
		/// Returns an enumerator that iterates through all of the objects in the ActiveStateToggleCollection collection.
		/// </summary>
		public IEnumerator<IActiveStateToggled> GetEnumerator()
		{
			return _wct._toggles.Keys.GetEnumerator();
		}

		/// <summary>
		/// Returns an enumerator that iterates through all of the objects in the ActiveStateToggleCollection collection.
		/// </summary>
		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		/// <summary>
		/// Copies the objects in the ActiveStateToggleCollection collection to the specified array starting at the specified index.
		/// </summary>
		void ICollection<IActiveStateToggled>.CopyTo(IActiveStateToggled[] array, int arrayIndex)
		{
			if (array == null)
			{
				throw new ArgumentNullException("array");
			}
			using IEnumerator<IActiveStateToggled> enumerator = GetEnumerator();
			while (enumerator.MoveNext())
			{
				IActiveStateToggled component = enumerator.Current;
				array[arrayIndex] = component;
				arrayIndex++;
			}
		}

		/// <summary>
		/// Not supported.
		/// </summary>
		void ICollection<IActiveStateToggled>.Add(IActiveStateToggled item)
		{
			throw new NotSupportedException();
		}

		/// <summary>
		/// Not supported.
		/// </summary>
		public bool Remove(IActiveStateToggled item)
		{
			throw new NotSupportedException();
		}

		/// <summary>
		/// Not supported.
		/// </summary>
		void ICollection<IActiveStateToggled>.Clear()
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Provides a read-only view of the IToggle objects in a ActiveStateToggleCollection collection.
	/// </summary>
	public class ToggleCollection : ICollection<IToggle>, IEnumerable<IToggle>, IEnumerable
	{
		private readonly ActiveStateToggleCollection _wct;

		/// <summary>
		/// Gets the number of toggled components in the ActiveStateToggleCollection collection.
		/// </summary>
		public int Count => _wct.Count;

		/// <summary>
		/// Gets whether this collection is read-only.
		/// </summary>
		bool ICollection<IToggle>.IsReadOnly => true;

		/// <summary>
		/// Creates a new ToggleCollection that provides a read-only view of the IToggle objects in the specified ActiveStateToggleCollection collection.
		/// </summary>
		public ToggleCollection(ActiveStateToggleCollection wct)
		{
			if (wct == null)
			{
				throw new ArgumentNullException("wct");
			}
			_wct = wct;
		}

		/// <summary>
		/// Returns whether the ActiveStateToggleCollection collection contains the specified toggle.
		/// </summary>
		public bool Contains(IToggle toggle)
		{
			if (toggle == null)
			{
				throw new ArgumentNullException("toggle");
			}
			return _wct._toggles.Values.Any((ToggleWithCallback twc) => twc.Toggle == toggle);
		}

		/// <summary>
		/// Returns an enumerator that iterates through the IToggle objects in the ActiveStateToggleCollection collection.
		/// </summary>
		public IEnumerator<IToggle> GetEnumerator()
		{
			foreach (ToggleWithCallback twc in _wct._toggles.Values)
			{
				yield return twc.Toggle;
			}
		}

		/// <summary>
		/// Returns an enumerator that iterates through the IToggle objects in the ActiveStateToggleCollection collection.
		/// </summary>
		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		/// <summary>
		/// Copies the IToggle objects in the ActiveStateToggleCollection collection to the specified array starting at the specified index.
		/// </summary>
		void ICollection<IToggle>.CopyTo(IToggle[] array, int arrayIndex)
		{
			if (array == null)
			{
				throw new ArgumentNullException("array");
			}
			using IEnumerator<IToggle> enumerator = GetEnumerator();
			while (enumerator.MoveNext())
			{
				IToggle toggle = enumerator.Current;
				array[arrayIndex] = toggle;
				arrayIndex++;
			}
		}

		/// <summary>
		/// Not supported.
		/// </summary>
		void ICollection<IToggle>.Add(IToggle item)
		{
			throw new NotSupportedException();
		}

		/// <summary>
		/// Not supported.
		/// </summary>
		bool ICollection<IToggle>.Remove(IToggle item)
		{
			throw new NotSupportedException();
		}

		/// <summary>
		/// Not supported.
		/// </summary>
		void ICollection<IToggle>.Clear()
		{
			throw new NotSupportedException();
		}
	}

	private readonly Dictionary<IActiveStateToggled, ToggleWithCallback> _toggles = new Dictionary<IActiveStateToggled, ToggleWithCallback>();

	/// <summary>
	/// Gets the number of objects that are toggled by this collection.
	/// </summary>
	public int Count => _toggles.Count;

	/// <summary>
	/// Gets or sets the IToggle object used to toggle the specified object.
	/// </summary>
	public IToggle this[IActiveStateToggled obj]
	{
		get
		{
			return _toggles[obj].Toggle;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (TryGetToggle(obj, out IToggle curToggle))
			{
				if (curToggle != value)
				{
					Remove(obj);
					Add(obj, value);
				}
			}
			else
			{
				Add(obj, value);
			}
		}
	}

	/// <summary>
	/// Returns whether this collection is read-only.
	/// </summary>
	bool ICollection<KeyValuePair<IActiveStateToggled, IToggle>>.IsReadOnly => false;

	/// <summary>
	/// Gets a read-only view of the objects in this ActiveStateToggleCollection collection.
	/// </summary>
	public ObjectCollection Objects { get; }

	/// <summary>
	/// Gets a read-only view of the toggles in this ActiveStateToggleCollection collection.
	/// </summary>
	public ToggleCollection Toggles { get; }

	/// <summary>
	/// Gets a read-only view of the objects in this ActiveStateToggleCollection collection.
	/// </summary>
	ICollection<IActiveStateToggled> IDictionary<IActiveStateToggled, IToggle>.Keys => Objects;

	/// <summary>
	/// Gets a read-only view of the toggles in this ActiveStateToggleCollection collection.
	/// </summary>
	ICollection<IToggle> IDictionary<IActiveStateToggled, IToggle>.Values => Toggles;

	/// <summary>
	/// Creates a new, empty ActiveStateToggleCollection collection.
	/// </summary>
	public ActiveStateToggleCollection()
	{
		Objects = new ObjectCollection(this);
		Toggles = new ToggleCollection(this);
	}

	/// <summary>
	/// Creates a new ActiveStateToggleCollection collection and copies all object-toggle pairs from the specified collection.
	/// </summary>
	public ActiveStateToggleCollection(IEnumerable<KeyValuePair<IActiveStateToggled, IToggle>> copyFrom)
		: this()
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		foreach (var (obj, toggle2) in copyFrom)
		{
			Add(obj, toggle2);
		}
	}

	/// <summary>
	/// Adds the specified object to be toggled by the specified IToggle object.
	/// </summary>
	public void Add(IActiveStateToggled obj, IToggle toggle)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		if (toggle == null)
		{
			throw new ArgumentNullException("toggle");
		}
		if (_toggles.ContainsKey(obj))
		{
			throw new ArgumentException("The specified component has already been added to the ActiveStateToggleCollection collection.");
		}
		toggle.IsOnChanged += _Callback;
		_toggles.Add(obj, new ToggleWithCallback(toggle, _Callback));
		obj.Active = toggle.IsOn;
		void _Callback(object? sender, EventArgs args)
		{
			obj.Active = toggle.IsOn;
		}
	}

	/// <summary>
	/// Adds the specified object to be toggled by the specified IToggle object.
	/// </summary>
	void ICollection<KeyValuePair<IActiveStateToggled, IToggle>>.Add(KeyValuePair<IActiveStateToggled, IToggle> objTogglePair)
	{
		Add(objTogglePair.Key, objTogglePair.Value);
	}

	/// <summary>
	/// Removes the specified object so that it is no longer toggled.
	/// </summary>
	/// <returns>Whether the specified object existed in this collection and was thus removed.</returns>
	public bool Remove(IActiveStateToggled obj)
	{
		if (_toggles.TryGetValue(obj, out ToggleWithCallback twc))
		{
			twc.Toggle.IsOnChanged -= twc.Callback;
			_toggles.Remove(obj);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the specified object-toggle pair so that it is no longer toggled.
	/// </summary>
	/// <returns>Whether the specified object-toggle pair existed in this collection and was thus removed.</returns>
	bool ICollection<KeyValuePair<IActiveStateToggled, IToggle>>.Remove(KeyValuePair<IActiveStateToggled, IToggle> objTogglePair)
	{
		if (((ICollection<KeyValuePair<IActiveStateToggled, IToggle>>)this).Contains(objTogglePair))
		{
			Remove(objTogglePair.Key);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes all objects so that they are no longer toggled.
	/// </summary>
	public void Clear()
	{
		foreach (ToggleWithCallback twc in _toggles.Values)
		{
			twc.Toggle.IsOnChanged -= twc.Callback;
		}
		_toggles.Clear();
	}

	/// <summary>
	/// Returns whether this ActiveStateToggleCollection collection contains the specified object.
	/// </summary>
	public bool ContainsObject(IActiveStateToggled obj)
	{
		return _toggles.ContainsKey(obj);
	}

	/// <summary>
	/// Returns whether this ActiveStateToggleCollection collection contains the specified object.
	/// </summary>
	bool IDictionary<IActiveStateToggled, IToggle>.ContainsKey(IActiveStateToggled key)
	{
		return ContainsObject(key);
	}

	/// <summary>
	/// Returns whether this ActiveStateToggleCollection collection contains an object with the specified toggle.
	/// </summary>
	bool ICollection<KeyValuePair<IActiveStateToggled, IToggle>>.Contains(KeyValuePair<IActiveStateToggled, IToggle> objTogglePair)
	{
		if (_toggles.TryGetValue(objTogglePair.Key, out ToggleWithCallback twc))
		{
			return objTogglePair.Value == twc.Toggle;
		}
		return false;
	}

	/// <summary>
	/// Attempts to get the toggle associated with the specified object, returning whether the object existed and, if so, outputting the toggle.
	/// </summary>
	public bool TryGetToggle(IActiveStateToggled obj, [MaybeNullWhen(false)] out IToggle toggle)
	{
		if (_toggles.TryGetValue(obj, out ToggleWithCallback twc))
		{
			toggle = twc.Toggle;
			return true;
		}
		toggle = null;
		return false;
	}

	/// <summary>
	/// Attempts to get the toggle associated with the specified object, returning whether the object existed and, if so, outputting the toggle.
	/// </summary>
	bool IDictionary<IActiveStateToggled, IToggle>.TryGetValue(IActiveStateToggled obj, [MaybeNullWhen(false)] out IToggle toggle)
	{
		return TryGetToggle(obj, out toggle);
	}

	/// <summary>
	/// Returns an enumerator that iterates through the pairs of toggled objects and their IToggle objects.
	/// </summary>
	public IEnumerator<KeyValuePair<IActiveStateToggled, IToggle>> GetEnumerator()
	{
		foreach (var (obj, twc) in _toggles)
		{
			yield return new KeyValuePair<IActiveStateToggled, IToggle>(obj, twc.Toggle);
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through the pairs of toggled objects and their IToggle objects.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Copies the object-toggle pairs in this collection to the specified array starting at arrayIndex;
	/// </summary>
	void ICollection<KeyValuePair<IActiveStateToggled, IToggle>>.CopyTo(KeyValuePair<IActiveStateToggled, IToggle>[] array, int arrayIndex)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		using IEnumerator<KeyValuePair<IActiveStateToggled, IToggle>> enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			KeyValuePair<IActiveStateToggled, IToggle> kvp = enumerator.Current;
			array[arrayIndex] = kvp;
			arrayIndex++;
		}
	}

	/// <summary>
	/// Refreshes the active state of all toggled components to match their IToggle objects.
	/// Typically this will be done automatically when adding a toggled component or when the value of the IToggle object changes,
	/// but if something manually changes the active status of a component, then it may need to be re-synced with its IToggle object.
	/// </summary>
	public void RefreshAll()
	{
		foreach (var (obj, twc) in _toggles)
		{
			obj.Active = twc.Toggle.IsOn;
		}
	}
}
