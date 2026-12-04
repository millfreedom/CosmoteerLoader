using System;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career;
using Halfling;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Displays and keeps up-to-date a label containing the player's current amount of fame.
/// </summary>
internal class PlayerFameLabel : Label
{
	private const float LERP_DURATION = 0.5f;

	private const float ALPHA_SPEED = 4f;

	private int? _prevFame;

	private int? _newFame;

	private Time _prevFameTime = Time.MinValue;

	private Time _lerpDuration;

	private SoundInstance? _tickUpSound;

	private SoundInstance? _tickDownSound;

	/// <summary>
	/// Gets the CareerGameModeManager that provides the fame value.
	/// </summary>
	public CareerGameModeManager GameMode { get; }

	/// <summary>
	/// Gets or sets the amount of fame that should be added to the player's fame to determine what to display.
	/// </summary>
	public int DisplayDelta { get; set; }

	/// <summary>
	/// Creates a new PlayerFameLabel that always displays the player's current fame.
	/// </summary>
	public PlayerFameLabel(CareerGameModeManager gameMode)
	{
		if (gameMode == null)
		{
			throw new ArgumentNullException("gameMode");
		}
		GameMode = gameMode;
		TextRenderer.XmlFormatting = true;
		ToolTips.TextProvider = Strings.KeyString("Hud/FameTip");
		BeforeFrameDraw += OnBeforeFrameDraw;
	}

	/// <summary>
	/// Called before the gui is rendered to the screen.
	/// </summary>
	private void OnBeforeFrameDraw(object? sender, EventArgs e)
	{
		double t = Mathx.InverseLerp(_prevFameTime, _prevFameTime + _lerpDuration, App.Clock.Time);
		int curFame = GameMode.PlayerFame + DisplayDelta;
		int valueOrDefault = _prevFame.GetValueOrDefault();
		if (!_prevFame.HasValue)
		{
			valueOrDefault = curFame;
			_prevFame = valueOrDefault;
		}
		valueOrDefault = _newFame.GetValueOrDefault();
		if (!_newFame.HasValue)
		{
			valueOrDefault = curFame;
			_newFame = valueOrDefault;
		}
		int lerpedFame = Mathx.Lerp(_prevFame.Value, _newFame.Value, t);
		if (curFame != _newFame)
		{
			_prevFame = lerpedFame;
			_prevFameTime = App.Clock.Time;
			int fameDelta = curFame - _newFame.Value;
			_lerpDuration = Mathx.Min(0.5f, (fameDelta <= 0) ? ((((float)(-fameDelta) - 0.5f) * (float?)GameApp.Rules.Game.GameGui.FameTickDownSound.Sounds?[0].Duration) ?? ((float)Time.MaxValue)) : ((((float)fameDelta - 0.5f) * (float?)GameApp.Rules.Game.GameGui.FameTickUpSound.Sounds?[0].Duration) ?? ((float)Time.MaxValue)));
			_newFame = curFame;
		}
		Text = lerpedFame.ToXmlFameString();
		if (curFame > lerpedFame)
		{
			PlayTickUpSound();
		}
		else if (curFame < lerpedFame)
		{
			PlayTickDownSound();
		}
		else
		{
			StopTickSounds();
		}
		if (GameMode.Game.Gui.Miniview.IsMouseOver)
		{
			RenderSettings.ColorScale = new Color(1f, 1f, 1f, Mathx.Max(RenderSettings.ColorScale.A - (float)App.Clock.DeltaTime * 4f, 0f));
		}
		else
		{
			RenderSettings.ColorScale = new Color(1f, 1f, 1f, Mathx.Min(RenderSettings.ColorScale.A + (float)App.Clock.DeltaTime * 4f, 1f));
		}
	}

	/// <summary>
	/// Starts playing the "fame tick up" sound if it is not already playing.
	/// Stops playing the "fame tick down" sound if it is playing.
	/// </summary>
	private async void PlayTickUpSound()
	{
		if (_tickDownSound != null)
		{
			_tickDownSound.Loop = false;
		}
		if (_tickUpSound == null)
		{
			_tickUpSound = App.Audio.Play(GameApp.Rules.Game.GameGui.FameTickUpSound, GameMode.Game.Gui.InterfaceAudioGroup, loop: true);
			if (_tickUpSound != null)
			{
				await _tickUpSound.UntilStopped();
			}
			_tickUpSound = null;
		}
	}

	/// <summary>
	/// Starts playing the "fame tick down" sound if it is not already playing.
	/// Stops playing the "fame tick up" sound if it is playing.
	/// </summary>
	private async void PlayTickDownSound()
	{
		if (_tickUpSound != null)
		{
			_tickUpSound.Loop = false;
		}
		if (_tickDownSound == null)
		{
			_tickDownSound = App.Audio.Play(GameApp.Rules.Game.GameGui.FameTickDownSound, AudioGroups.Interface, loop: true);
			if (_tickDownSound != null)
			{
				await _tickDownSound.UntilStopped();
			}
			_tickDownSound = null;
		}
	}

	/// <summary>
	/// Stops the fame tick sounds from playing if they are playing.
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
