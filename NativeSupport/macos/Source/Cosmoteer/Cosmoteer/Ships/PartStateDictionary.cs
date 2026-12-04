using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Halfling.Collections;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores a state for each part, with the ability to override the state in blueprint mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PartStateDictionary<TKey, TState> : IEnumerable<KeyValuePair<TKey, (TState? State, TState? BlueprintState)>>, IEnumerable where TKey : notnull where TState : struct, IEquatable<TState>
{
	[Serialize(Alias = "States")]
	private readonly Dictionary<TKey, TState> _states;

	[Serialize(Alias = "BlueprintStates")]
	private readonly Dictionary<TKey, TState> _blueprintStates;

	/// <summary>
	/// Gets the number of physical part states.
	/// </summary>
	public int StateCount => _states.Count;

	/// <summary>
	/// Gets the number of blueprint part states. (This is only those that are overriding the physical states.)
	/// </summary>
	public int BlueprintStateCount => _blueprintStates.Count;

	/// <summary>
	/// Creates a new empty PartStateDictionary.
	/// </summary>
	public PartStateDictionary()
	{
		_states = new Dictionary<TKey, TState>();
		_blueprintStates = new Dictionary<TKey, TState>();
	}

	/// <summary>
	/// Reads a PartStateDictionary from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected PartStateDictionary(GenericSerialReader reader)
	{
		_states = reader.ReadOptionalFromPath<Dictionary<TKey, TState>>("States", null) ?? new Dictionary<TKey, TState>();
		_blueprintStates = reader.ReadOptionalFromPath<Dictionary<TKey, TState>>("BlueprintStates", null) ?? new Dictionary<TKey, TState>();
	}

	/// <summary>
	/// Gets the state for the specified part.
	/// </summary>
	public TState? Get(TKey key, bool blueprintMode = false)
	{
		if (blueprintMode && _blueprintStates.TryGetValue(key, out var state))
		{
			return state;
		}
		if (_states.TryGetValue(key, out state))
		{
			return state;
		}
		return null;
	}

	/// <summary>
	/// Sets the state for the specified part, or null to remove the state.
	/// </summary>
	public void Set(TKey key, TState? state, bool blueprintMode = false)
	{
		if (blueprintMode)
		{
			if (state.HasValue && _states.TryGetValue(key, out var curState) && curState.Equals(state.Value))
			{
				_blueprintStates.Remove(key);
			}
			else if (state.HasValue)
			{
				_blueprintStates[key] = state.Value;
			}
			else
			{
				_blueprintStates.Remove(key);
			}
		}
		else if (state.HasValue)
		{
			_states[key] = state.Value;
		}
		else
		{
			_states.Remove(key);
		}
	}

	/// <summary>
	/// Copies all blueprint states to the physical states and then clears the blueprint states.
	/// </summary>
	public void ApplyAllBlueprintStates(Action<TKey, TState>? onApplied = null)
	{
		foreach (KeyValuePair<TKey, TState> kvp in _blueprintStates)
		{
			if (!_states.TryGetValue(kvp.Key, out var curState) || !curState.Equals(kvp.Value))
			{
				_states[kvp.Key] = kvp.Value;
				onApplied?.Invoke(kvp.Key, kvp.Value);
			}
		}
		_blueprintStates.Clear();
	}

	/// <summary>
	/// Returns whether the specified key is present in this dictionary.
	/// </summary>
	public bool ContainsKey(TKey key)
	{
		if (!_states.ContainsKey(key))
		{
			return _blueprintStates.ContainsKey(key);
		}
		return true;
	}

	/// <summary>
	/// Returns whether there are any blueprint states that match the specified condition.
	/// </summary>
	public bool HasBlueprintStates(Func<KeyValuePair<TKey, TState>, bool> condition)
	{
		return _blueprintStates.Any(condition);
	}

	/// <summary>
	/// Removes all states from this dictionary.
	/// </summary>
	public void Clear()
	{
		_states.Clear();
		_blueprintStates.Clear();
	}

	/// <summary>
	/// Removes all states matching the specified predicate.
	/// </summary>
	public void RemoveAll(Predicate<KeyValuePair<TKey, TState>> predicate)
	{
		_states.RemoveAll(predicate);
		_blueprintStates.RemoveAll(predicate);
	}

	/// <summary>
	/// Returns a dictionary containing all of the states in this dictionary, with the blueprint states overriding the physical states when conflicting.
	/// </summary>
	public Dictionary<TKey, TState> GetMergedBlueprintStates()
	{
		Dictionary<TKey, TState> merged = new Dictionary<TKey, TState>(_states);
		foreach (KeyValuePair<TKey, TState> kvp in _blueprintStates)
		{
			merged[kvp.Key] = kvp.Value;
		}
		return merged;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the states in this dictionary.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the states in this dictionary.
	/// </summary>
	public IEnumerator<KeyValuePair<TKey, (TState? State, TState? BlueprintState)>> GetEnumerator()
	{
		TKey key;
		TState value;
		foreach (KeyValuePair<TKey, TState> state2 in _states)
		{
			state2.Deconstruct(out key, out value);
			TKey key2 = key;
			TState state = value;
			if (_blueprintStates.TryGetValue(key2, out var blueprintState))
			{
				yield return new KeyValuePair<TKey, (TState?, TState?)>(key2, (state, blueprintState));
			}
			else
			{
				yield return new KeyValuePair<TKey, (TState?, TState?)>(key2, (state, null));
			}
		}
		foreach (KeyValuePair<TKey, TState> blueprintState3 in _blueprintStates)
		{
			blueprintState3.Deconstruct(out key, out value);
			TKey key3 = key;
			TState blueprintState2 = value;
			if (!_states.ContainsKey(key3))
			{
				yield return new KeyValuePair<TKey, (TState?, TState?)>(key3, (null, blueprintState2));
			}
		}
	}
}
