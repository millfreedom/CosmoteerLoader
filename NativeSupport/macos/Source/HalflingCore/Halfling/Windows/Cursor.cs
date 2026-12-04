using System;
using Halfling.Geometry;
using Halfling.IO;
using Halfling.Serialization;

namespace Halfling.Windows;

/// <summary>
/// Stores the data for a single hardware-rendered cursor.
/// </summary>
[TrackMultipleReferences]
public abstract class Cursor : IDisposable
{
	/// <summary>
	/// Stores the parameters that were passed in to the Cursor during creation.
	/// </summary>
	public class CreationParameters
	{
		/// <summary>
		/// Gets the file path from which this Cursor was originally loaded, or null if it was not loaded from a file.
		/// </summary>
		public AbsolutePath? FilePath { get; }

		/// <summary>
		/// Gets the operating system cursor that is represented by this Cursor, or null if this cursor does not represent an operating system cursor.
		/// </summary>
		public OSCursor? OSCursor { get; }

		/// <summary>
		/// Gets the pixel location on the cursor without any scaling that determines where the cursor is rendered relative to the exact mouse location.
		/// </summary>
		public IntVector2 HotSpot { get; }

		/// <summary>
		/// Gets the factor by which the original cursor image is scaled.
		/// </summary>
		public float Scale { get; }

		/// <summary>
		/// Creates a new CreationParameters object.
		/// </summary>
		public CreationParameters(AbsolutePath? filePath, OSCursor? osCursor, IntVector2 hotSpot, float scale)
		{
			FilePath = filePath;
			OSCursor = osCursor;
			HotSpot = hotSpot;
			Scale = scale;
		}
	}

	/// <summary>
	/// Gets the pixel size of the cursor without any scaling.
	/// </summary>
	public IntVector2 Size { get; }

	/// <summary>
	/// Gets the parameters that were used to create this Cursor.
	/// </summary>
	public CreationParameters CreateParams { get; }

	/// <summary>
	/// Initializes a new Cursor with the specified values.
	/// </summary>
	protected Cursor(IntVector2 size, CreationParameters createParams)
	{
		Size = size;
		CreateParams = createParams;
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this Cursor.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this Cursor.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
	}
}
