using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Animation;
using Halfling.Gui.Components.Graphics;

namespace Halfling.Gui.Animation;

/// <summary>
/// Contains all of the built-in animateable property types.
/// </summary>
public static class AnimProps
{
	/// <summary>
	/// A basic implementation of IAnimPropertyType that delegates its implementation to methods passed into the constructor.
	/// </summary>
	public class DelegatingPropertyType : IAnimPropertyType
	{
		public delegate float GetCurrentValueCallback(Widget widget);

		public delegate void SetValueCallback(Widget widget, float val);

		private readonly GetCurrentValueCallback _getCurrentValue;

		private readonly SetValueCallback _setValue;

		/// <summary>
		/// Creates a new DelegatingPropertyType object that delegates its IAnimPropertyType implementation to the specified callbacks.
		/// </summary>
		public DelegatingPropertyType(GetCurrentValueCallback getCurrentValue, SetValueCallback setValue)
		{
			if (getCurrentValue == null)
			{
				throw new ArgumentNullException("getCurrentValue");
			}
			if (setValue == null)
			{
				throw new ArgumentNullException("setValue");
			}
			_getCurrentValue = getCurrentValue;
			_setValue = setValue;
		}

		/// <summary>
		/// Returns the current value of the property on the specified widget.
		/// </summary>
		public float GetCurrentValue(Widget widget)
		{
			return _getCurrentValue(widget);
		}

		/// <summary>
		/// Applies the specified value to the property on the specified widget.
		/// </summary>
		public void SetValue(Widget widget, float val)
		{
			_setValue(widget, val);
		}
	}

	/// <summary>
	/// An animation property type that adjusts the red vertex color component of a particular GuiSprite object.
	/// </summary>
	public class GuiSpriteVertexRed : IAnimPropertyType
	{
		private static readonly int BASE_HASH = "GuiSpriteVertexRed".GetHashCode();

		private readonly GuiSprite _guiSprite;

		/// <summary>
		/// Creates a new GuiSpriteVertexRed animation property that adjusts the red vertex color component of the specified GuiSprite object.
		/// </summary>
		public GuiSpriteVertexRed(GuiSprite guiSprite)
		{
			if (guiSprite == null)
			{
				throw new ArgumentNullException("guiSprite");
			}
			_guiSprite = guiSprite;
		}

		/// <summary>
		/// Determines whether the specified object is equal to the current object.
		/// </summary>
		/// <returns>
		/// true if the specified object  is equal to the current object; otherwise, false.
		/// </returns>
		/// <param name="obj">The object to compare with the current object. </param>
		public override bool Equals(object? obj)
		{
			if (obj is GuiSpriteVertexRed gsvr)
			{
				return gsvr._guiSprite == _guiSprite;
			}
			return false;
		}

		/// <summary>
		/// Serves as a hash function for a particular type.
		/// </summary>
		/// <returns>
		/// A hash code for the current object.
		/// </returns>
		public override int GetHashCode()
		{
			return BASE_HASH ^ _guiSprite.GetHashCode();
		}

		/// <summary>
		/// Returns the current value of the property on the specified widget.
		/// </summary>
		public float GetCurrentValue(Widget widget)
		{
			return _guiSprite.VertexColor.R;
		}

		/// <summary>
		/// Applies the specified value to the property on the specified widget.
		/// </summary>
		public void SetValue(Widget widget, float val)
		{
			Color cur = _guiSprite.VertexColor;
			cur.R = val;
			_guiSprite.VertexColor = cur;
		}
	}

	/// <summary>
	/// An animation property type that adjusts the green vertex color component of a particular GuiSprite object.
	/// </summary>
	public class GuiSpriteVertexGreen : IAnimPropertyType
	{
		private static readonly int BASE_HASH = "GuiSpriteVertexGreen".GetHashCode();

		private readonly GuiSprite _guiSprite;

		/// <summary>
		/// Creates a new GuiSpriteVertexGreen animation property that adjusts the green vertex color component of the specified GuiSprite object.
		/// </summary>
		public GuiSpriteVertexGreen(GuiSprite guiSprite)
		{
			if (guiSprite == null)
			{
				throw new ArgumentNullException("guiSprite");
			}
			_guiSprite = guiSprite;
		}

		/// <summary>
		/// Determines whether the specified object is equal to the current object.
		/// </summary>
		/// <returns>
		/// true if the specified object  is equal to the current object; otherwise, false.
		/// </returns>
		/// <param name="obj">The object to compare with the current object. </param>
		public override bool Equals(object? obj)
		{
			if (obj is GuiSpriteVertexGreen gsvg)
			{
				return gsvg._guiSprite == _guiSprite;
			}
			return false;
		}

		/// <summary>
		/// Serves as a hash function for a particular type.
		/// </summary>
		/// <returns>
		/// A hash code for the current object.
		/// </returns>
		public override int GetHashCode()
		{
			return BASE_HASH ^ _guiSprite.GetHashCode();
		}

		/// <summary>
		/// Returns the current value of the property on the specified widget.
		/// </summary>
		public float GetCurrentValue(Widget widget)
		{
			return _guiSprite.VertexColor.G;
		}

		/// <summary>
		/// Applies the specified value to the property on the specified widget.
		/// </summary>
		public void SetValue(Widget widget, float val)
		{
			Color cur = _guiSprite.VertexColor;
			cur.G = val;
			_guiSprite.VertexColor = cur;
		}
	}

	/// <summary>
	/// An animation property type that adjusts the blue vertex color component of a particular GuiSprite object.
	/// </summary>
	public class GuiSpriteVertexBlue : IAnimPropertyType
	{
		private static readonly int BASE_HASH = "GuiSpriteVertexBlue".GetHashCode();

		private readonly GuiSprite _guiSprite;

		/// <summary>
		/// Creates a new GuiSpriteVertexBlue animation property that adjusts the green vertex color component of the specified GuiSprite object.
		/// </summary>
		public GuiSpriteVertexBlue(GuiSprite guiSprite)
		{
			if (guiSprite == null)
			{
				throw new ArgumentNullException("guiSprite");
			}
			_guiSprite = guiSprite;
		}

		/// <summary>
		/// Determines whether the specified object is equal to the current object.
		/// </summary>
		/// <returns>
		/// true if the specified object  is equal to the current object; otherwise, false.
		/// </returns>
		/// <param name="obj">The object to compare with the current object. </param>
		public override bool Equals(object? obj)
		{
			if (obj is GuiSpriteVertexBlue gsvb)
			{
				return gsvb._guiSprite == _guiSprite;
			}
			return false;
		}

		/// <summary>
		/// Serves as a hash function for a particular type.
		/// </summary>
		/// <returns>
		/// A hash code for the current object.
		/// </returns>
		public override int GetHashCode()
		{
			return BASE_HASH ^ _guiSprite.GetHashCode();
		}

		/// <summary>
		/// Returns the current value of the property on the specified widget.
		/// </summary>
		public float GetCurrentValue(Widget widget)
		{
			return _guiSprite.VertexColor.B;
		}

		/// <summary>
		/// Applies the specified value to the property on the specified widget.
		/// </summary>
		public void SetValue(Widget widget, float val)
		{
			Color cur = _guiSprite.VertexColor;
			cur.B = val;
			_guiSprite.VertexColor = cur;
		}
	}

	/// <summary>
	/// An animation property type that adjusts the alpha vertex color component of a particular GuiSprite object.
	/// </summary>
	public class GuiSpriteVertexAlpha : IAnimPropertyType
	{
		private static readonly int BASE_HASH = "GuiSpriteVertexAlpha".GetHashCode();

		private readonly GuiSprite _guiSprite;

		/// <summary>
		/// Creates a new GuiSpriteVertexAlpha animation property that adjusts the green vertex color component of the specified GuiSprite object.
		/// </summary>
		public GuiSpriteVertexAlpha(GuiSprite guiSprite)
		{
			if (guiSprite == null)
			{
				throw new ArgumentNullException("guiSprite");
			}
			_guiSprite = guiSprite;
		}

		/// <summary>
		/// Determines whether the specified object is equal to the current object.
		/// </summary>
		/// <returns>
		/// true if the specified object  is equal to the current object; otherwise, false.
		/// </returns>
		/// <param name="obj">The object to compare with the current object. </param>
		public override bool Equals(object? obj)
		{
			if (obj is GuiSpriteVertexAlpha gsva)
			{
				return gsva._guiSprite == _guiSprite;
			}
			return false;
		}

		/// <summary>
		/// Serves as a hash function for a particular type.
		/// </summary>
		/// <returns>
		/// A hash code for the current object.
		/// </returns>
		public override int GetHashCode()
		{
			return BASE_HASH ^ _guiSprite.GetHashCode();
		}

		/// <summary>
		/// Returns the current value of the property on the specified widget.
		/// </summary>
		public float GetCurrentValue(Widget widget)
		{
			return _guiSprite.VertexColor.A;
		}

		/// <summary>
		/// Applies the specified value to the property on the specified widget.
		/// </summary>
		public void SetValue(Widget widget, float val)
		{
			Color cur = _guiSprite.VertexColor;
			cur.A = val;
			_guiSprite.VertexColor = cur;
		}
	}

	/// <summary>
	/// A property that adjusts Widget.RenderSettings.LocationOffset.X.
	/// </summary>
	public static readonly IAnimPropertyType XOffset = new DelegatingPropertyType((Widget w) => w.RenderSettings.LocationOffset.X, (Widget w, float val) =>
	{
		Vector2 locationOffset = w.RenderSettings.LocationOffset;
		locationOffset.X = val;
		w.RenderSettings.LocationOffset = locationOffset;
	});

	/// <summary>
	/// A property that adjusts Widget.RenderSettings.LocationOffset.Y.
	/// </summary>
	public static readonly IAnimPropertyType YOffset = new DelegatingPropertyType((Widget w) => w.RenderSettings.LocationOffset.Y, (Widget w, float val) =>
	{
		Vector2 locationOffset = w.RenderSettings.LocationOffset;
		locationOffset.Y = val;
		w.RenderSettings.LocationOffset = locationOffset;
	});

	/// <summary>
	/// A property that adjusts Widget.RenderSettings.ScaleFactor.X.
	/// </summary>
	public static readonly IAnimPropertyType XScale = new DelegatingPropertyType((Widget w) => w.RenderSettings.ScaleFactor.X, (Widget w, float val) =>
	{
		Vector2 scaleFactor = w.RenderSettings.ScaleFactor;
		scaleFactor.X = val;
		w.RenderSettings.ScaleFactor = scaleFactor;
	});

	/// <summary>
	/// A property that adjusts Widget.RenderSettings.ScaleFactor.Y.
	/// </summary>
	public static readonly IAnimPropertyType YScale = new DelegatingPropertyType((Widget w) => w.RenderSettings.ScaleFactor.Y, (Widget w, float val) =>
	{
		Vector2 scaleFactor = w.RenderSettings.ScaleFactor;
		scaleFactor.Y = val;
		w.RenderSettings.ScaleFactor = scaleFactor;
	});

	/// <summary>
	/// A property that adjusts Widget.RenderSettings.Rotation.
	/// </summary>
	public static readonly IAnimPropertyType Rotation = new DelegatingPropertyType((Widget w) => w.RenderSettings.Rotation, (Widget w, float val) =>
	{
		w.RenderSettings.Rotation = val;
	});

	/// <summary>
	/// A property that adjusts Widget.RenderSettings.ColorScale.R.
	/// </summary>
	public static readonly IAnimPropertyType Red = new DelegatingPropertyType((Widget w) => w.RenderSettings.ColorScale.R, (Widget w, float val) =>
	{
		Color colorScale = w.RenderSettings.ColorScale;
		colorScale.R = val;
		w.RenderSettings.ColorScale = colorScale;
	});

	/// <summary>
	/// A property that adjusts Widget.RenderSettings.ColorScale.G.
	/// </summary>
	public static readonly IAnimPropertyType Green = new DelegatingPropertyType((Widget w) => w.RenderSettings.ColorScale.G, (Widget w, float val) =>
	{
		Color colorScale = w.RenderSettings.ColorScale;
		colorScale.G = val;
		w.RenderSettings.ColorScale = colorScale;
	});

	/// <summary>
	/// A property that adjusts Widget.RenderSettings.ColorScale.B.
	/// </summary>
	public static readonly IAnimPropertyType Blue = new DelegatingPropertyType((Widget w) => w.RenderSettings.ColorScale.B, (Widget w, float val) =>
	{
		Color colorScale = w.RenderSettings.ColorScale;
		colorScale.B = val;
		w.RenderSettings.ColorScale = colorScale;
	});

	/// <summary>
	/// A property that adjusts Widget.RenderSettings.ColorScale.A.
	/// </summary>
	public static readonly IAnimPropertyType Alpha = new DelegatingPropertyType((Widget w) => w.RenderSettings.ColorScale.A, (Widget w, float val) =>
	{
		Color colorScale = w.RenderSettings.ColorScale;
		colorScale.A = val;
		w.RenderSettings.ColorScale = colorScale;
	});
}
