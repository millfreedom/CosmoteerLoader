using System;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Displays and keeps up-to-date a label containing the player's current amount of money.
/// </summary>
internal class PlayerMoneyLabel : Label
{
	private const float LERP_DURATION = 0.5f;

	private const float ALPHA_SPEED = 4f;

	private int? _prevMoney;

	private int? _newMoney;

	private Time _prevMoneyTime = Time.MinValue;

	private SoundInstance? _tickUpSound;

	private SoundInstance? _tickDownSound;

	private int _oneFrameAnticipated;

	private Time _flashTime;

	private int _flashCount;

	private Time _flashInterval;

	/// <summary>
	/// Gets the GameRoot that owns this PlayerMoneyLabel.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets or sets the function that creates the text from the money amount, or null to use the default format.
	/// </summary>
	public Func<int, string>? OverrideTextFormat { get; set; }

	/// <summary>
	/// Gets or sets the size of the font to use for anticipated deltas.
	/// </summary>
	public int AnticipatedFontSize { get; set; }

	/// <summary>
	/// Gets or sets the amount of money that should be added to the player's money to determine what to display.
	/// </summary>
	public int DisplayDelta { get; set; }

	/// <summary>
	/// Creates a new PlayerMoneyLabel that always displays the player's current money.
	/// </summary>
	public PlayerMoneyLabel(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		TextRenderer.XmlFormatting = true;
		ToolTips.TextProvider = Strings.KeyString("Hud/MoneyTip");
		BeforeFrameDraw += OnBeforeFrameDraw;
	}

	/// <summary>
	/// Adds an anticipated increase or decrease in player funds that should be displayed for one frame.
	/// </summary>
	public void AddOneFrameAnticipated(int delta)
	{
		_oneFrameAnticipated += delta;
	}

	/// <summary>
	/// Causes this money label to flash red.
	/// </summary>
	public void Flash(int flashCount, Time flashInterval)
	{
		_flashTime = App.Clock.Time;
		_flashCount = flashCount;
		_flashInterval = flashInterval;
	}

	/// <summary>
	/// Called before the gui is rendered to the screen.
	/// </summary>
	private void OnBeforeFrameDraw(object? sender, EventArgs e)
	{
		double t = Mathx.InverseLerp(_prevMoneyTime, _prevMoneyTime + 0.5f, App.Clock.Time);
		int curMoney = Game.LocalPlayerMoney + DisplayDelta;
		int valueOrDefault = _prevMoney.GetValueOrDefault();
		if (!_prevMoney.HasValue)
		{
			valueOrDefault = curMoney;
			_prevMoney = valueOrDefault;
		}
		valueOrDefault = _newMoney.GetValueOrDefault();
		if (!_newMoney.HasValue)
		{
			valueOrDefault = curMoney;
			_newMoney = valueOrDefault;
		}
		int lerpedMoney = Mathx.Lerp(_prevMoney.Value, _newMoney.Value, t);
		if (curMoney != _newMoney)
		{
			_prevMoney = lerpedMoney;
			_prevMoneyTime = App.Clock.Time;
			_newMoney = curMoney;
		}
		Text = OverrideTextFormat?.Invoke(lerpedMoney) ?? lerpedMoney.ToXmlMoneyString();
		int totalAnticipated = Game.LocalPlayerState.AnticipatedMoneyDelta + _oneFrameAnticipated;
		if (totalAnticipated > 0)
		{
			Text = WidgetRules.Instance.MoneyRefundTextColor.FormatWithXml($"<s{AnticipatedFontSize}>+{totalAnticipated}</s{AnticipatedFontSize}> ") + Text;
		}
		else if (totalAnticipated < 0)
		{
			Text = $"<s{AnticipatedFontSize}><bad>{totalAnticipated}</bad></s{AnticipatedFontSize}> " + Text;
		}
		_oneFrameAnticipated = 0;
		if (_flashCount > 0 && Mathx.Blink(App.Clock.Time - _flashTime, _flashInterval, _flashInterval, _flashCount) > 0.5f)
		{
			TextRenderer.Color = WidgetRules.Instance.InsufficientMoneyTextColor;
		}
		else
		{
			TextRenderer.Color = ((lerpedMoney >= 0) ? WidgetRules.Instance.MoneyTextColor : WidgetRules.Instance.InsufficientMoneyTextColor);
		}
		if (curMoney > lerpedMoney)
		{
			PlayTickUpSound();
		}
		else if (curMoney < lerpedMoney)
		{
			PlayTickDownSound();
		}
		else
		{
			StopTickSounds();
		}
		if (Game.Gui.Miniview.IsMouseOver)
		{
			RenderSettings.ColorScale = new Color(1f, 1f, 1f, Mathx.Max(RenderSettings.ColorScale.A - (float)App.Clock.DeltaTime * 4f, 0f));
		}
		else
		{
			RenderSettings.ColorScale = new Color(1f, 1f, 1f, Mathx.Min(RenderSettings.ColorScale.A + (float)App.Clock.DeltaTime * 4f, 1f));
		}
	}

	/// <summary>
	/// Starts playing the "money tick up" sound if it is not already playing.
	/// Stops playing the "money tick down" sound if it is playing.
	/// </summary>
	private async void PlayTickUpSound()
	{
		if (_tickDownSound != null)
		{
			_tickDownSound.Loop = false;
		}
		if (_tickUpSound == null)
		{
			_tickUpSound = App.Audio.Play(GameApp.Rules.Game.GameGui.MoneyTickUpSound, Game.Gui.InterfaceAudioGroup, loop: true);
			if (_tickUpSound != null)
			{
				await _tickUpSound.UntilStopped();
			}
			_tickUpSound = null;
		}
	}

	/// <summary>
	/// Starts playing the "money tick down" sound if it is not already playing.
	/// Stops playing the "money tick up" sound if it is playing.
	/// </summary>
	private async void PlayTickDownSound()
	{
		if (_tickUpSound != null)
		{
			_tickUpSound.Loop = false;
		}
		if (_tickDownSound == null)
		{
			_tickDownSound = App.Audio.Play(GameApp.Rules.Game.GameGui.MoneyTickDownSound, AudioGroups.Interface, loop: true);
			if (_tickDownSound != null)
			{
				await _tickDownSound.UntilStopped();
			}
			_tickDownSound = null;
		}
	}

	/// <summary>
	/// Stops the money tick sounds from playing if they are playing.
	/// </summary>
	private void StopTickSounds()
	{
		if (_tickDownSound != null)
		{
			_tickDownSound.Loop = false;
		}
		if (_tickUpSound != null)
		{
			_tickUpSound.Loop = false;
		}
	}
}
