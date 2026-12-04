using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Graphics;

/// <summary>
/// Manages the UVRect of a WidgetSingleSprite depending on a mode and sprite/outer rects.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetSpriteUVManager
{
	private IRectProvider p_spriteRectProvider;

	private IRectProvider p_outerRectProvider;

	/// <summary>
	/// Gets or sets whether this WidgetSpriteUVManager will adjust the given WidgetSingleSprite's UVRect.
	/// Set this to false to not modify its UVRect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool Enabled
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (Sprite != null)
				{
					RefreshUVs();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the IRectProvider used to position the sprite.
	/// </summary>
	public IRectProvider SpriteRectProvider
	{
		get
		{
			return p_spriteRectProvider;
		}
		[MemberNotNull("p_spriteRectProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_spriteRectProvider)
			{
				if (p_spriteRectProvider != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_spriteRectProvider, "ScreenRectChanged", OnSpriteOrOuterRectChanged);
				}
				p_spriteRectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_spriteRectProvider, "ScreenRectChanged", OnSpriteOrOuterRectChanged);
				if (Enabled && Sprite != null)
				{
					RefreshUVs();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the IRectProvider containing the largest area that the sprite may occupy.
	/// </summary>
	public IRectProvider OuterRectProvider
	{
		get
		{
			return p_outerRectProvider;
		}
		[MemberNotNull("p_outerRectProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_outerRectProvider)
			{
				if (p_outerRectProvider != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_outerRectProvider, "ScreenRectChanged", OnSpriteOrOuterRectChanged);
				}
				p_outerRectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_outerRectProvider, "ScreenRectChanged", OnSpriteOrOuterRectChanged);
				if (Enabled && Sprite != null)
				{
					RefreshUVs();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the WidgetSingleSprite whose UVRect will be modified.
	/// </summary>
	public IWidgetSprite? Sprite
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (Enabled && field != null)
				{
					RefreshUVs();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the UVRect that will be used when the entire sprite should be displayed.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Rect BaseUVRect
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				if (Enabled && Sprite != null)
				{
					RefreshUVs();
				}
			}
		}
	} = new Rect(0f, 0f, 1f, 1f);

	/// <summary>
	/// Gets or sets how the Sprite's UVRect's X and Width will be calculated.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public SpriteUVMode UMode
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (Enabled && Sprite != null)
				{
					RefreshUVs();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets how the Sprite's UVRect's Y and Height will be calculated.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public SpriteUVMode VMode
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (Enabled && Sprite != null)
				{
					RefreshUVs();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets distance over which the Sprite's U coordinates will repeat when UMode is Repeat.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float RepeatWidth
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				if (Enabled && Sprite != null && UMode == SpriteUVMode.Repeat)
				{
					RefreshUVs();
				}
			}
		}
	} = 32f;

	/// <summary>
	/// Gets or sets the distance over which the Sprite's V coordinates will repeat when VMode is Repeat.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float RepeatHeight
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				if (Enabled && Sprite != null && VMode == SpriteUVMode.Repeat)
				{
					RefreshUVs();
				}
			}
		}
	} = 32f;

	/// <summary>
	/// Creates a new WidgetSpriteUVManager.
	/// </summary>
	/// <param name="spriteRectProvider">The IRectProvider used to position the sprite.</param>
	/// <param name="outerRectProvider">The IRectProvider containing the largest area that the sprite may occupy.</param>
	/// <param name="sprite">The WidgetSingleSprite whose UVRect will be modified.</param>
	/// <param name="enabled">Whether this WidgetSpriteUVManager will adjust the given WidgetSingleSprite's UVRect.</param>
	public WidgetSpriteUVManager(IRectProvider spriteRectProvider, IRectProvider outerRectProvider, IWidgetSprite sprite, bool enabled = true)
	{
		if (spriteRectProvider == null)
		{
			throw new ArgumentNullException("spriteRectProvider");
		}
		if (outerRectProvider == null)
		{
			throw new ArgumentNullException("outerRectProvider");
		}
		SpriteRectProvider = spriteRectProvider;
		OuterRectProvider = outerRectProvider;
		Sprite = sprite;
		Enabled = enabled;
	}

	/// <summary>
	/// Copies settings from the specified WidgetSpriteUVManager.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetSpriteUVManager other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		Enabled = other.Enabled;
		BaseUVRect = other.BaseUVRect;
		UMode = other.UMode;
		VMode = other.VMode;
		RepeatWidth = other.RepeatWidth;
		RepeatHeight = other.RepeatHeight;
	}

	/// <summary>
	/// Called when either the inner or outer rects has changed.
	/// </summary>
	private void OnSpriteOrOuterRectChanged(object? sender, RectEventArgs e)
	{
		if (Enabled && Sprite != null)
		{
			RefreshUVs();
		}
	}

	/// <summary>
	/// Should be called whenever UVs need to be recalculated.
	/// </summary>
	private void RefreshUVs()
	{
		Rect spriteRect = SpriteRectProvider.ScreenRect;
		Rect outerRect = OuterRectProvider.ScreenRect;
		Rect uv = default;
		switch (UMode)
		{
		case SpriteUVMode.Stretch:
			uv.X = BaseUVRect.X;
			uv.Width = BaseUVRect.Width;
			break;
		case SpriteUVMode.Crop:
		{
			float t2 = (spriteRect.X - outerRect.X) / outerRect.Width;
			uv.X = BaseUVRect.X + BaseUVRect.Width * t2;
			t2 = spriteRect.Width / outerRect.Width;
			uv.Width = BaseUVRect.Width * t2;
			break;
		}
		case SpriteUVMode.Repeat:
		{
			float factor = outerRect.Width / RepeatWidth;
			float t = (spriteRect.X - outerRect.X) / outerRect.Width * factor;
			uv.X = BaseUVRect.X + BaseUVRect.Width * t;
			t = spriteRect.Width / outerRect.Width * factor;
			uv.Width = BaseUVRect.Width * t;
			break;
		}
		default:
			throw new NotSupportedException($"Unknown SpriteUVMode '{UMode}'.");
		}
		switch (VMode)
		{
		case SpriteUVMode.Stretch:
			uv.Y = BaseUVRect.Y;
			uv.Height = BaseUVRect.Height;
			break;
		case SpriteUVMode.Crop:
		{
			float t4 = (spriteRect.Y - outerRect.Y) / outerRect.Height;
			uv.Y = BaseUVRect.Y + BaseUVRect.Height * t4;
			t4 = spriteRect.Height / outerRect.Height;
			uv.Height = BaseUVRect.Height * t4;
			break;
		}
		case SpriteUVMode.Repeat:
		{
			float factor2 = outerRect.Height / RepeatHeight;
			float t3 = (spriteRect.Y - outerRect.Y) / outerRect.Height * factor2;
			uv.Y = BaseUVRect.Y + BaseUVRect.Height * t3;
			t3 = spriteRect.Height / outerRect.Height * factor2;
			uv.Height = BaseUVRect.Height * t3;
			break;
		}
		default:
			throw new NotSupportedException($"Unknown SpriteUVMode '{UMode}'.");
		}
		Sprite.UVRect = uv;
	}
}
