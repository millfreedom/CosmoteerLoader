using Halfling.Application;
using Halfling.Audio;
using Halfling.Developer;
using Halfling.Graphics;
using Halfling.Input;
using Halfling.Platforms;
using Halfling.Random;
using Halfling.Scripting;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;
using Halfling.Timing;
using Halfling.Windows;

namespace Halfling;

/// <summary>
/// Contains references to global application components.
/// </summary>
public static class App
{
	/// <summary>
	/// Contains properties that allow the App properties to be set.
	/// </summary>
	public static class Setters
	{
		public static BinarySerializer BinarySerializer
		{
			set
			{
				App.BinarySerializer = value;
			}
		}

		public static ObjectTextSerializer ObjectTextSerializer
		{
			set
			{
				App.ObjectTextSerializer = value;
			}
		}

		public static ObjectBitsSerializer ObjectBitsSerializer
		{
			set
			{
				App.ObjectBitsSerializer = value;
			}
		}

		public static Platform Platform
		{
			set
			{
				App.Platform = value;
			}
		}

		public static Window Window
		{
			set
			{
				App.Window = value;
			}
		}

		public static GraphicsManager Graphics
		{
			set
			{
				App.Graphics = value;
			}
		}

		public static AudioManager Audio
		{
			set
			{
				App.Audio = value;
			}
		}

		public static InputManager Input
		{
			set
			{
				App.Input = value;
			}
		}

		public static RealTimeClock Clock
		{
			set
			{
				App.Clock = value;
			}
		}

		public static Director Director
		{
			set
			{
				App.Director = value;
			}
		}

		public static Rand Rand
		{
			set
			{
				App.Rand = value;
			}
		}

		public static AppPreferences Preferences
		{
			set
			{
				App.Preferences = value;
			}
		}

		public static ScriptManager Scripts
		{
			set
			{
				App.Scripts = value;
			}
		}

		public static DeveloperTools Dev
		{
			set
			{
				App.Dev = value;
			}
		}
	}

	/// <summary>
	/// Gets the object used to serialize and deserialize objects from binary data sources.
	/// </summary>
	public static BinarySerializer BinarySerializer { get; private set; }

	/// <summary>
	/// Gets the object used to serialize and deserialize objects from ObjectText data sources.
	/// </summary>
	public static ObjectTextSerializer ObjectTextSerializer { get; private set; }

	/// <summary>
	/// Gets the object used to serialize and deserialize objects from ObjectBits data sources.
	/// </summary>
	public static ObjectBitsSerializer ObjectBitsSerializer { get; private set; }

	/// <summary>
	/// Gets teh component that abstracts OS-specific functionality and created OS-specific objects.
	/// </summary>
	public static Platform Platform { get; private set; }

	/// <summary>
	/// Gets the component that controls the state of the application window.
	/// </summary>
	public static Window Window { get; private set; }

	/// <summary>
	/// Gets the component that manages textures and shaders and renders graphics to the screen.
	/// </summary>
	public static GraphicsManager Graphics { get; private set; }

	/// <summary>
	/// Gets the component used to create and play sounds.
	/// </summary>
	public static AudioManager Audio { get; private set; }

	/// <summary>
	/// Gets the component used to read the user input.
	/// </summary>
	public static InputManager Input { get; private set; }

	/// <summary>
	/// Gets the component used to read mouse input.
	/// </summary>
	public static Mouse Mouse => Input.Mouse;

	/// <summary>
	/// Gets the component used to read keyboard input.
	/// </summary>
	public static Keyboard Keyboard => Input.Keyboard;

	/// <summary>
	/// Gets the component used to get the current clock time.
	/// </summary>
	public static RealTimeClock Clock { get; private set; }

	/// <summary>
	/// Gets the object that manages general application flow.
	/// </summary>
	public static Director Director { get; private set; }

	/// <summary>
	/// Gets the global random number generator.
	/// </summary>
	public static Rand Rand { get; private set; }

	/// <summary>
	/// Gets the global application preferences that are persisted to disk when the application exits.
	/// </summary>
	public static AppPreferences Preferences { get; private set; }

	/// <summary>
	/// Gets the ScriptManager that loads, manages, and executes the application's various scripts.
	/// </summary>
	public static ScriptManager Scripts { get; private set; }

	/// <summary>
	/// Gets the DeveloperTools object. This is typically unavailable in release builds.
	/// </summary>
	public static DeveloperTools Dev { get; private set; }
}
