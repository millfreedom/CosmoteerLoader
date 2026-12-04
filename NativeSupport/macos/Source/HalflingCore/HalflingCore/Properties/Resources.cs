using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace HalflingCore.Properties;

/// <summary>
///   A strongly-typed resource class, for looking up localized strings, etc.
/// </summary>
[GeneratedCode("System.Resources.Tools.StronglyTypedResourceBuilder", "16.0.0.0")]
[DebuggerNonUserCode]
[CompilerGenerated]
internal class Resources
{
	private static ResourceManager resourceMan;

	private static CultureInfo resourceCulture;

	/// <summary>
	///   Returns the cached ResourceManager instance used by this class.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Advanced)]
	internal static ResourceManager ResourceManager
	{
		get
		{
			if (resourceMan == null)
			{
				ResourceManager temp = new InstalledResourceManager();
				resourceMan = temp;
			}
			return resourceMan;
		}
	}

	/// <summary>
	///   Overrides the current thread's CurrentUICulture property for all
	///   resource lookups using this strongly typed resource class.
	/// </summary>
	[EditorBrowsable(EditorBrowsableState.Advanced)]
	internal static CultureInfo Culture
	{
		get
		{
			return resourceCulture;
		}
		set
		{
			resourceCulture = value;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] ArrowDown
	{
		get
		{
			object obj = ResourceManager.GetObject("ArrowDown", resourceCulture);
			return (byte[])obj;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] ArrowLeft
	{
		get
		{
			object obj = ResourceManager.GetObject("ArrowLeft", resourceCulture);
			return (byte[])obj;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] ArrowRight
	{
		get
		{
			object obj = ResourceManager.GetObject("ArrowRight", resourceCulture);
			return (byte[])obj;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] ArrowUp
	{
		get
		{
			object obj = ResourceManager.GetObject("ArrowUp", resourceCulture);
			return (byte[])obj;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] CheckEmpty
	{
		get
		{
			object obj = ResourceManager.GetObject("CheckEmpty", resourceCulture);
			return (byte[])obj;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] CheckFull
	{
		get
		{
			object obj = ResourceManager.GetObject("CheckFull", resourceCulture);
			return (byte[])obj;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] ColorblindShader
	{
		get
		{
			object obj = ResourceManager.GetObject("ColorblindShader", resourceCulture);
			return (byte[])obj;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] DefaultCircleShader
	{
		get
		{
			object obj = ResourceManager.GetObject("DefaultCircleShader", resourceCulture);
			return (byte[])obj;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] DefaultParticleShader
	{
		get
		{
			object obj = ResourceManager.GetObject("DefaultParticleShader", resourceCulture);
			return (byte[])obj;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] DefaultShader
	{
		get
		{
			object obj = ResourceManager.GetObject("DefaultShader", resourceCulture);
			return (byte[])obj;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] RadioEmpty
	{
		get
		{
			object obj = ResourceManager.GetObject("RadioEmpty", resourceCulture);
			return (byte[])obj;
		}
	}

	/// <summary>
	///   Looks up a localized resource of type System.Byte[].
	/// </summary>
	internal static byte[] RadioFull
	{
		get
		{
			object obj = ResourceManager.GetObject("RadioFull", resourceCulture);
			return (byte[])obj;
		}
	}

	internal Resources()
	{
	}
}
