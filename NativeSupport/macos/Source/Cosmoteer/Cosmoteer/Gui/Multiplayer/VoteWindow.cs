using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Commands;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Gui.Multiplayer;

/// <summary>
/// Allows players to vote on a joint decision.
/// </summary>
internal class VoteWindow : WindowBox
{
	/// <summary>
	/// Gets which mode of voting will be used.
	/// </summary>
	public enum VoteMode
	{
		/// <summary>
		/// A majority of votes must be cast in favor to pass the vote.
		/// </summary>
		Majority,
		/// <summary>
		/// All votes must be cast in favor to pass the vote.
		/// </summary>
		Unanimous
	}

	/// <summary>
	/// Contains the result of the player vote.
	/// </summary>
	public enum VoteResult
	{
		Passed,
		Failed
	}

	/// <summary>
	/// Sent by a player to cast their vote.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "PlayerVote")]
	public class MPPlayerVoteInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the vote in which the sending player's vote is being cast.
		/// </summary>
		[Serialize]
		public CommandID VoteID { get; private set; }

		/// <summary>
		/// Gets the sending player's vote.
		/// </summary>
		[Serialize]
		public bool Vote { get; private set; }

		/// <summary>
		/// Creates a new MPPlayerVoteInput.
		/// </summary>
		public MPPlayerVoteInput(CommandID voteID, bool vote)
		{
			VoteID = voteID;
			Vote = vote;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.Gui.OngoingVotes.TryGetValue(VoteID, out VoteWindow window))
			{
				if (Vote)
				{
					window._yesVotes.Add(playerID);
					window._noVotes.Remove(playerID);
				}
				else
				{
					window._yesVotes.Remove(playerID);
					window._noVotes.Add(playerID);
				}
				window.RefreshVotes();
				VoteResult? result = window.GetResult();
				if (result.HasValue)
				{
					VoteResult result2 = result.GetValueOrDefault();
					window._voteCompletionSource.SetResult(result2);
				}
			}
		}
	}

	private readonly TaskCompletionSource<VoteResult> _voteCompletionSource = new TaskCompletionSource<VoteResult>();

	private readonly GameRoot _game;

	private readonly CommandID _voteID;

	private readonly VoteMode _mode;

	private readonly ToggleButton _yesBtn;

	private readonly ToggleButton _noBtn;

	private readonly Label _passedLbl;

	private readonly Label _failedLbl;

	private readonly Label _waitingLbl;

	private readonly HashSet<MessengerID> _yesVotes = new HashSet<MessengerID>();

	private readonly HashSet<MessengerID> _noVotes = new HashSet<MessengerID>();

	/// <summary>
	/// Creates a new VoteWindow.
	/// </summary>
	private VoteWindow(GameRoot game, CommandID voteID, VoteMode mode, string description, MessengerID? initialYesVote)
		: base(WidgetRules.Instance.FixedWindowBox)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (description == null)
		{
			throw new ArgumentNullException("description");
		}
		_game = game;
		_voteID = voteID;
		_mode = mode;
		if (initialYesVote.HasValue)
		{
			_yesVotes.Add(initialYesVote.Value);
		}
		TitleTextProvider = Strings.KeyString("Multiplayer/Vote");
		Width = 400f;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AutoSize.Anchor = new Vector2(0.5f, 0.5f);
		CloseButton.SelfActive = false;
		ResizeController.SelfActive = false;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(10f);
		ChildMask.CopySettingsFrom(WidgetRules.Instance.MaskedLayoutBox.ChildMask);
		Label descriptionLbl = new Label();
		descriptionLbl.Text = description;
		descriptionLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		descriptionLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
		descriptionLbl.TextRenderer.XmlFormatting = true;
		AddChild(descriptionLbl);
		LayoutBox buttonsBox = new LayoutBox();
		buttonsBox.NineSlice.Flags = NineSliceFlags.None;
		buttonsBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AddChild(buttonsBox);
		bool canVote = !game.Mode.Init.MPPlayers.Find((MPPlayerInit p) => p.PlayerID == game.NetManager.LocalPlayerID).IsObserver;
		_yesBtn = new ToggleButton(ToggleButton.Style.Check);
		_yesBtn.SelfInputActive = canVote;
		_yesBtn.StateNormalTextRenderer.XmlFormatting = true;
		_yesBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		_yesBtn.StatePressedTextRenderer.XmlFormatting = true;
		_yesBtn.StateDisabledTextRenderer.XmlFormatting = true;
		_yesBtn.PercentileRect = new Rect(0f, 0f, 50f, 0f);
		_yesBtn.Right = -5f;
		_yesBtn.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_yesBtn.SelectionController.EnableSelect = false;
		_yesBtn.SelectionController.EnableDeselect = false;
		_yesBtn.Clicked += OnYesClicked;
		buttonsBox.AddChild(_yesBtn);
		_noBtn = new ToggleButton(ToggleButton.Style.Check);
		_noBtn.SelfInputActive = canVote;
		_noBtn.StateNormalTextRenderer.XmlFormatting = true;
		_noBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		_noBtn.StatePressedTextRenderer.XmlFormatting = true;
		_noBtn.StateDisabledTextRenderer.XmlFormatting = true;
		_noBtn.PercentileRect = new Rect(50f, 0f, 50f, 0f);
		_noBtn.Left = 5f;
		_noBtn.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_noBtn.SelectionController.EnableSelect = false;
		_noBtn.SelectionController.EnableDeselect = false;
		_noBtn.Clicked += OnNoClicked;
		buttonsBox.AddChild(_noBtn);
		_passedLbl = new Label();
		_passedLbl.SelfActive = false;
		_passedLbl.TextProvider = Strings.KeyString("Multiplayer/VotePassed");
		_passedLbl.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_passedLbl.TextRenderer.XmlFormatting = true;
		buttonsBox.AddChild(_passedLbl);
		_failedLbl = new Label();
		_failedLbl.SelfActive = false;
		_failedLbl.TextProvider = Strings.KeyString("Multiplayer/VoteFailed");
		_failedLbl.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_failedLbl.TextRenderer.XmlFormatting = true;
		buttonsBox.AddChild(_failedLbl);
		_waitingLbl = new Label();
		_waitingLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
		_waitingLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AddChild(_waitingLbl);
		RefreshVotes();
		Parented += OnParented;
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(this);
	}

	/// <summary>
	/// Displays a vote to the local player.
	/// </summary>
	public static async Task<VoteResult> ShowVote(GameRoot game, CommandID voteID, VoteMode mode, string description, MessengerID? initialYesVote = null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		VoteWindow window = new VoteWindow(game, voteID, mode, description, initialYesVote);
		game.Gui.FloatingWindows.AddChild(window);
		game.Gui.OngoingVotes.Add(voteID, window);
		VoteResult result = await window._voteCompletionSource.Task;
		game.Gui.OngoingVotes.Remove(voteID);
		await game.NetManager.UntilNetworkTimeElapsed(1f);
		window.RenderingDeactivated += delegate
		{
			game.Gui.FloatingWindows.Children.Remove(window);
		};
		window.SelfActive = false;
		return result;
	}

	/// <summary>
	/// Called when this VoteWindow is parented into the UI.
	/// </summary>
	private void OnParented(object? sender, ParentEventArgs e)
	{
		Location = Root.RectProvider.ScreenRect.Center - Size / 2f;
	}

	/// <summary>
	/// Called when the local player clicks to vote yes.
	/// </summary>
	private void OnYesClicked(object? sender, EventArgs e)
	{
		_game.NetManager.EnqueueInput(new MPPlayerVoteInput(_voteID, vote: true));
	}

	/// <summary>
	/// Called when the local player clicks to vote no.
	/// </summary>
	private void OnNoClicked(object? sender, EventArgs e)
	{
		_game.NetManager.EnqueueInput(new MPPlayerVoteInput(_voteID, vote: false));
	}

	/// <summary>
	/// Refreshes the UI with updated vote totals.
	/// </summary>
	private void RefreshVotes()
	{
		VoteResult? result = GetResult();
		if (result.HasValue)
		{
			VoteResult result2 = result.GetValueOrDefault();
			_yesBtn.SelfActive = false;
			_noBtn.SelfActive = false;
			_passedLbl.SelfActive = result2 == VoteResult.Passed;
			_failedLbl.SelfActive = result2 == VoteResult.Failed;
			_waitingLbl.TextProvider = Strings.KeyStringFmt("Multiplayer/VoteWaitingFmt", 0);
		}
		else
		{
			int yesVotes = GetYesVotes();
			int noVotes = GetNoVotes();
			_yesBtn.IsSelected = _yesVotes.Contains(_game.NetManager.LocalPlayerID);
			_yesBtn.TextProvider = Strings.KeyStringFmt("Multiplayer/VoteYesFmt", yesVotes);
			_noBtn.IsSelected = _noVotes.Contains(_game.NetManager.LocalPlayerID);
			_noBtn.TextProvider = Strings.KeyStringFmt("Multiplayer/VoteNoFmt", noVotes);
			int remaining = _game.HumanPlayerCount - yesVotes - noVotes;
			_waitingLbl.TextProvider = Strings.KeyStringFmt("Multiplayer/VoteWaitingFmt", remaining);
		}
	}

	/// <summary>
	/// Gets the total number of yes votes.
	/// </summary>
	private int GetYesVotes()
	{
		return Enumerable.Count(_yesVotes, (MessengerID id) => _game.HumanPlayersByID.ContainsKey(id));
	}

	/// <summary>
	/// Gets the total number of no votes.
	/// </summary>
	private int GetNoVotes()
	{
		return Enumerable.Count(_noVotes, (MessengerID id) => _game.HumanPlayersByID.ContainsKey(id));
	}

	/// <summary>
	/// Returns the result of the vote, or null if there is no result yet.
	/// </summary>
	private VoteResult? GetResult()
	{
		switch (_mode)
		{
		case VoteMode.Majority:
		{
			int threshold = _game.HumanPlayerCount / 2 + 1;
			if (GetYesVotes() >= threshold)
			{
				return VoteResult.Passed;
			}
			if (GetNoVotes() >= threshold)
			{
				return VoteResult.Failed;
			}
			return null;
		}
		case VoteMode.Unanimous:
			if (GetYesVotes() >= _game.HumanPlayerCount)
			{
				return VoteResult.Passed;
			}
			if (GetNoVotes() > 0)
			{
				return VoteResult.Failed;
			}
			return null;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}
}
