using System;
using Halfling.Geometry;

namespace Halfling.Gui.Components.Rects;

public class SimpleMaxRectProvider : SimpleRectProvider
{
	private Vector2 _maxScreenSize;

	public Vector2 MaxScreenSize
	{
		get
		{
			return _maxScreenSize;
		}
		set
		{
			if (!value.Equals(in _maxScreenSize))
			{
				_maxScreenSize = value;
				MaxScreenSizeChanged?.Invoke(_sender, EventArgs.Empty);
			}
		}
	}

	public override event EventHandler<EventArgs>? MaxScreenSizeChanged;

	public SimpleMaxRectProvider(Rect screenRect, object? sender, Vector2 maxScreenSize)
		: base(screenRect, sender)
	{
		MaxScreenSize = maxScreenSize;
	}

	public void SetData(Rect screenRect, Vector2 maxScreenSize)
	{
		bool rectChanged = !screenRect.Equals(ScreenRect);
		bool maxChanged = !maxScreenSize.Equals(MaxScreenSize);
		Rect oldScreenRect = ScreenRect;
		_screenRect = screenRect;
		_maxScreenSize = maxScreenSize;
		if (maxChanged)
		{
			MaxScreenSizeChanged?.Invoke(_sender, EventArgs.Empty);
		}
		if (rectChanged)
		{
			OnScreenRectChanged(oldScreenRect);
		}
	}
}
