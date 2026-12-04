using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Halfling.Pooling;

namespace Halfling.Input;

/// <summary>
/// Manages mouse, keyboard, and game pad input.
/// </summary>
public abstract class InputManager : IDisposable, InputManager.IHiddenMethods
{
	/// <summary>
	/// Contains methods for InputManager that can only be called by casting it to an IHiddenMethods interface.
	/// </summary>
	public interface IHiddenMethods
	{
		/// <summary>
		/// Adds the specified IInputEventSource to the list of objects whose InvokeEvents() methods
		/// should be called during Poll() after all input data has been set.
		/// </summary>
		void RegisterEventSource(IInputEventSource eventSource);

		/// <summary>
		/// Removes the specified IInputEventSource from the list of objects whose InvokeEvents() methods
		/// will be called during Poll().
		/// </summary>
		void UnregisterEventSource(IInputEventSource eventSource);
	}

	private readonly Lock _lockObj = new Lock();

	private readonly InputButton?[] _buttonCache = new InputButton[Enum.GetValues(typeof(InputButtonID)).Cast<int>().Max() + 1];

	private readonly InputAxis?[] _axisCache = new InputAxis[Enum.GetValues(typeof(InputAxisID)).Cast<int>().Max() + 1];

	private readonly Input2Axis?[] _float2AxisCache = new Input2Axis[Enum.GetValues(typeof(Input2AxisID)).Cast<int>().Max() + 1];

	private readonly InputIntAxis?[] _intAxisCache = new InputIntAxis[Enum.GetValues(typeof(InputIntAxisID)).Cast<int>().Max() + 1];

	private readonly InputInt2Axis?[] _int2AxisCache = new InputInt2Axis[Enum.GetValues(typeof(InputInt2AxisID)).Cast<int>().Max() + 1];

	private readonly List<IInputEventSource> _eventSources = new List<IInputEventSource>();

	/// <summary>
	/// The input buttons and axises associated with the player's mouse and cursor.
	/// </summary>
	public abstract Mouse Mouse { get; }

	/// <summary>
	/// The input buttons associated with the player's keyboard.
	/// </summary>
	public abstract Keyboard Keyboard { get; }

	/// <summary>
	/// Gets the InputButton that corresponds with the specified InputButtonID.
	/// </summary>
	public InputButton this[InputButtonID id]
	{
		get
		{
			InputButton ret = _buttonCache[(int)id];
			if (ret == null)
			{
				using (_lockObj.EnterScope())
				{
					InputButton[] buttonCache = _buttonCache;
					int num = (int)id;
					if (buttonCache[num] == null)
					{
						buttonCache[num] = CreateButton(id);
					}
					ret = _buttonCache[(int)id];
				}
			}
			return ret;
		}
	}

	/// <summary>
	/// Gets the InputAxis that corresponds with the specified InputAxisID.
	/// </summary>
	public InputAxis this[InputAxisID id]
	{
		get
		{
			InputAxis ret = _axisCache[(int)id];
			if (ret == null)
			{
				using (_lockObj.EnterScope())
				{
					InputAxis[] axisCache = _axisCache;
					int num = (int)id;
					if (axisCache[num] == null)
					{
						axisCache[num] = CreateFloatAxis(id);
					}
					ret = _axisCache[(int)id];
				}
			}
			return ret;
		}
	}

	/// <summary>
	/// Gets the Input2Axis that corresponds with the specified Input2AxisID.
	/// </summary>
	public Input2Axis this[Input2AxisID id]
	{
		get
		{
			Input2Axis ret = _float2AxisCache[(int)id];
			if (ret == null)
			{
				using (_lockObj.EnterScope())
				{
					if (_float2AxisCache[(int)id] == null)
					{
						if (id != Input2AxisID.MouseVelocity)
						{
							throw new NotSupportedException($"InputFloat2AxisID '{id}' is not supported.");
						}
						_float2AxisCache[(int)id] = new WrappingInput2Axis(this, this[InputAxisID.MouseXVelocity], this[InputAxisID.MouseYVelocity]);
					}
					ret = _float2AxisCache[(int)id];
				}
			}
			return ret;
		}
	}

	/// <summary>
	/// Gets the InputIntAxis that corresponds with the specified InputIntAxisID.
	/// </summary>
	public InputIntAxis this[InputIntAxisID id]
	{
		get
		{
			InputIntAxis ret = _intAxisCache[(int)id];
			if (ret == null)
			{
				using (_lockObj.EnterScope())
				{
					InputIntAxis[] intAxisCache = _intAxisCache;
					int num = (int)id;
					if (intAxisCache[num] == null)
					{
						intAxisCache[num] = CreateIntAxis(id);
					}
					ret = _intAxisCache[(int)id];
				}
			}
			return ret;
		}
	}

	/// <summary>
	/// Gets the InputInt2Axis that corresponds with the specified InputInt2AxisID.
	/// </summary>
	public InputInt2Axis this[InputInt2AxisID id]
	{
		get
		{
			InputInt2Axis ret = _int2AxisCache[(int)id];
			if (ret == null)
			{
				using (_lockObj.EnterScope())
				{
					if (_int2AxisCache[(int)id] == null)
					{
						if (id != InputInt2AxisID.CursorLocation)
						{
							throw new NotSupportedException($"InputInt2AxisID '{id}' is not supported.");
						}
						_int2AxisCache[(int)id] = new WrappingInputInt2Axis(this, this[InputIntAxisID.CursorXLocation], this[InputIntAxisID.CursorYLocation]);
					}
					ret = _int2AxisCache[(int)id];
				}
			}
			return ret;
		}
	}

	/// <summary>
	/// Gets all of the InputButton objects provided by this InputManager.
	/// </summary>
	public IEnumerable<KeyValuePair<InputButtonID, InputButton>> AllButtons
	{
		get
		{
			foreach (InputButtonID id in Enum.GetValues(typeof(InputButtonID)))
			{
				yield return new KeyValuePair<InputButtonID, InputButton>(id, this[id]);
			}
		}
	}

	/// <summary>
	/// Gets all of the InputAxis objects provided by this InputManager.
	/// </summary>
	public IEnumerable<KeyValuePair<InputAxisID, InputAxis>> AllAxises
	{
		get
		{
			foreach (InputAxisID id in Enum.GetValues(typeof(InputAxisID)))
			{
				yield return new KeyValuePair<InputAxisID, InputAxis>(id, this[id]);
			}
		}
	}

	/// <summary>
	/// Gets all of the InputIntAxis objects provided by this InputManager.
	/// </summary>
	public IEnumerable<KeyValuePair<InputIntAxisID, InputIntAxis>> AllIntAxises
	{
		get
		{
			foreach (InputIntAxisID id in Enum.GetValues(typeof(InputIntAxisID)))
			{
				yield return new KeyValuePair<InputIntAxisID, InputIntAxis>(id, this[id]);
			}
		}
	}

	/// <summary>
	/// Gets all of the Input2Axis objects provided by this InputManager.
	/// </summary>
	public IEnumerable<KeyValuePair<Input2AxisID, Input2Axis>> All2Axises
	{
		get
		{
			foreach (Input2AxisID id in Enum.GetValues(typeof(Input2AxisID)))
			{
				yield return new KeyValuePair<Input2AxisID, Input2Axis>(id, this[id]);
			}
		}
	}

	/// <summary>
	/// Gets all of the InputInt2Axis objects provided by this InputManager.
	/// </summary>
	public IEnumerable<KeyValuePair<InputInt2AxisID, InputInt2Axis>> AllInt2Axises
	{
		get
		{
			foreach (InputInt2AxisID id in Enum.GetValues(typeof(InputInt2AxisID)))
			{
				yield return new KeyValuePair<InputInt2AxisID, InputInt2Axis>(id, this[id]);
			}
		}
	}

	/// <summary>
	/// Gets or sets the IInputFilter object, if any, used to modify the states of inputs as they are retrieved.
	/// </summary>
	public abstract IInputFilter? InputFilter { get; set; }

	/// <summary>
	/// Releases any unmanaged resources allocated by this InputManager.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this InputManager.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
	}

	/// <summary>
	/// Updates the state of all inputs and invokes any state-changed events.
	/// </summary>
	public void Poll()
	{
		UpdateState();
		using TempList<IInputEventSource> sources = TempList<IInputEventSource>.Alloc(_eventSources);
		int count = sources.Count;
		for (int i = 0; i < count; i++)
		{
			sources[i].InvokeEvents();
		}
	}

	/// <summary>
	/// Can be called to clear all input states to their defaults.
	/// This will take effect after the next Poll().
	/// </summary>
	public abstract void ClearAllInputs();

	/// <summary>
	/// Overrides the value of the specified input button so that it always matches the specified IInputButton.
	/// </summary>
	public abstract void OverrideButton(InputButtonID id, IInputButton overrideWith);

	/// <summary>
	/// Overrides the value of the specified input axis so that it always matches the specified IInputAxis.
	/// </summary>
	public abstract void OverrideAxis(InputAxisID id, IInputAxis<float> overrideWith);

	/// <summary>
	/// Overrides the value of the specified input axis so that it always matches the specified IInputAxis.
	/// </summary>
	public abstract void OverrideIntAxis(InputIntAxisID id, IInputAxis<int> overrideWith);

	/// <summary>
	/// Sets the current value of the specified input axis.
	/// </summary>
	public abstract void SetAxisValue(InputAxisID id, float value);

	/// <summary>
	/// Sets the current value of the specified int input axis.
	/// </summary>
	public abstract void SetIntAxisValue(InputIntAxisID id, int value);

	/// <summary>
	/// Returns the debug text to be printed by the Director.
	/// </summary>
	public abstract string GetDebugText();

	/// <summary>
	/// Adds the specified IInputEventSource to the list of objects whose InvokeEvents() methods
	/// should be called during Poll() after all input data has been set.
	/// </summary>
	void IHiddenMethods.RegisterEventSource(IInputEventSource eventSource)
	{
		if (eventSource == null)
		{
			throw new ArgumentNullException("eventSource");
		}
		_eventSources.Add(eventSource);
	}

	/// <summary>
	/// Removes the specified IInputEventSource from the list of objects whose InvokeEvents() methods
	/// will be called during Poll().
	/// </summary>
	void IHiddenMethods.UnregisterEventSource(IInputEventSource eventSource)
	{
		if (eventSource == null)
		{
			throw new ArgumentNullException("eventSource");
		}
		_eventSources.Remove(eventSource);
	}

	/// <summary>
	/// Will be called when the state of all the inputs should be updated to match the state from the hardware.
	/// </summary>
	protected abstract void UpdateState();

	/// <summary>
	/// Creates the InputButton that corresponds with the specified RawButton identifier.
	/// </summary>
	protected abstract InputButton CreateButton(InputButtonID btn);

	/// <summary>
	/// Creates the InputAxis that corresponds with the specified RawFloatAxis identifier.
	/// </summary>
	protected abstract InputAxis CreateFloatAxis(InputAxisID axis);

	/// <summary>
	/// Creates the InputIntAxis that corresponds with the specified RawIntAxis identifier.
	/// </summary>
	protected abstract InputIntAxis CreateIntAxis(InputIntAxisID axis);
}
