using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Poker;
using CinematicPoker.Engine.Telemetry;
using CinematicPoker.Web.Coaching;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace CinematicPoker.Web.Pages
{
    /// <summary>
    /// Post-hand coach hosted by the table page. The engine records public
    /// facts; this page only shows them and switches the existing WebGL
    /// canvas into the separate saloon scene.
    /// </summary>
    public partial class Home : IDisposable
    {
        private const int CoachAnalysisBudgetSeconds = 2;

        private readonly CoachHistoryBuffer _coachHistory = new CoachHistoryBuffer();
        private readonly CoachFlowController _coachFlow = new CoachFlowController();
        private readonly List<string> _coachMetrics = new List<string>();
        private readonly List<CoachCardFace> _coachBoardFaces = new List<CoachCardFace>();
        private readonly List<CoachPlayerHand> _coachPlayerHands = new List<CoachPlayerHand>();

        private HandReviewRecorder _coachRecorder;
        private HandReviewService _coachService;
        private CancellationTokenSource _coachCts = new CancellationTokenSource();
        private DotNetObjectReference<Home> _coachRef;
        private HeroDecisionSnapshot _coachOffer;
        private CompletedHandRecord _coachShownHand;
        private CompletedHandRecord _coachPreviewHand;
        private HandReview _coachReview;
        private ElementReference _coachPanelRef;

        private CoachMode _coachMode = CoachMode.OnRequest;
        private string _coachSessionId = "local";
        private string _coachSceneReason = "";
        private string _coachModel;
        private string _coachClip;
        private bool _coachOpen;
        private bool _coachUseScene;
        private bool? _coach3dOk;
        private bool _coachKeyOpen;
        private bool _coachKeyTracked;
        private bool _coachHighlight;
        private bool _coachPreview;
        private bool _coachPreviewOpened;
        private bool _coachPreviewKey;
        private bool _coachPreviewHighlight;
        private bool _coachPreviewWin;
        private bool _coachPreviewRaiseWin;
        private bool _coachPreviewFlushWin;
        private bool _coachPreviewCallWin;
        private bool _coachPreviewShortCall;
        private string _coachPreviewSeat = "";
        private bool _coachLoaded;
        private bool _coachEscapeBound;
        private bool _coachFocusPending;
        private int _coachRequest;
        private long _coachSeq;
        private DateTime _coachOpenedUtc;

        private bool CanReview =>
            !_isGuest
            && !_coachPreview
            && !_coachOpen
            // A result window is on screen only after the hand has ended, so a
            // stale "your turn" flag must not hide the coach button there.
            && (_banner != null || !_awaitingHuman)
            // While a hand is still live the record belongs to the prior pot.
            && (_game?.Phase != GamePhase.HandInProgress || _handHasCompleted)
            && ReviewableHand is { Complete: true };

        // Prefer the hand this sitting just finished. History's newest entry
        // can belong to an earlier sitting once saved hands finish loading.
        private CompletedHandRecord ReviewableHand =>
            _coachRecorder?.LastFinished is { Complete: true } finished
                ? finished
                : _coachRecorder?.LastCompleted;

        private bool CoachCanAdvance =>
            !_coachPreview
            && _coachOpen
            && _coachFlow.OpenedBetweenHands
            && _awaitingNextHand
            && _coachFlow.OpenedHandId != null
            && _coachFlow.OpenedHandId == _coachRecorder?.LastCompleted?.HandId;

        /// <summary>Paint the NEXT HAND plaque in QA preview; tap only dismisses.</summary>
        private bool CoachShowsNextButton => _coachPreview || CoachCanAdvance;

        /// <summary>
        /// The victory certificate exists only after the main player (seat 0)
        /// won the pot. A loss or a split keeps the result window and has
        /// nothing to return to, so the button stays off.
        /// </summary>
        private bool CoachCanViewCertificate =>
            _coachOpen
            && !_sessionOver
            && _playerWonPot
            && _banner != null;

        private bool CoachAtShowdown =>
            _coachShownHand != null
            && !_coachShownHand.WonByFolds
            && _coachShownHand.RevealedHands != null
            && _coachShownHand.RevealedHands.Count > 0;

        private bool CoachCanHighlight =>
            _coachReview?.HighlightCodes != null && _coachReview.HighlightCodes.Count > 0;

        /// <summary>Off uses the burgundy Fold capsule; on uses the bronze Bet capsule.</summary>
        private string CoachHighlightSlice => _coachHighlight ? "bet" : "fold";

        private string CoachAdvanceLabel => "NEXT HAND";

        private sealed record CoachPortrait(string Id, string DisplayName, string Icon128);

        private static readonly CoachPortrait[] SaloonCoachRoster =
        {
            new("jake", "Jake", "img/ui/coach-saloon-jake-128.png"),
            new("marcus", "Marcus", "img/ui/coach-saloon-marcus-128.png"),
            new("rosa", "Rosa", "img/ui/coach-saloon-rosa-128.png"),
        };

        private static readonly CoachPortrait[] OctagonCoachRoster =
        {
            new("damon", "Damon Cage", "img/ui/coach-octagon-damon-128.png"),
            new("kofi", "Kofi Bell", "img/ui/coach-octagon-kofi-128.png"),
            new("silas", "Silas Reed", "img/ui/coach-octagon-silas-128.png"),
            new("nina", "Nina Vale", "img/ui/coach-octagon-nina-128.png"),
        };

        // Picked once per game in BeginCoachSession and kept for every hand.
        private string _saloonCoachId = "jake";
        private string _octagonCoachId = "damon";

        private CoachPortrait ActiveSaloonCoach =>
            Array.Find(SaloonCoachRoster, c => c.Id == _saloonCoachId) ?? SaloonCoachRoster[0];

        private CoachPortrait ActiveOctagonCoach =>
            Array.Find(OctagonCoachRoster, c => c.Id == _octagonCoachId) ?? OctagonCoachRoster[0];

        private CoachPortrait ActiveCoachPortrait =>
            OctagonCoach ? ActiveOctagonCoach : ActiveSaloonCoach;

        private void PickCoachesForNewGame()
        {
            _saloonCoachId = SaloonCoachRoster[_rng.Next(SaloonCoachRoster.Length)].Id;
            _octagonCoachId = OctagonCoachRoster[_rng.Next(OctagonCoachRoster.Length)].Id;
        }

        private bool OctagonCoach => _tableScene == "street";

        private string CoachDisplayName => ActiveCoachPortrait.DisplayName;

        private string CoachDisplayNameUpper => ActiveCoachPortrait.DisplayName.ToUpperInvariant();

        private string CoachInitial => ActiveCoachPortrait.DisplayName.Length > 0
            ? ActiveCoachPortrait.DisplayName[..1].ToUpperInvariant()
            : "C";

        private string CoachAdviceIcon => $"{ActiveCoachPortrait.Icon128}?v=1";

        private string GameRootClass =>
            "game3d"
            + (_victoryGalleryPreview ? " victory-gallery-preview" : "")
            + (_hudBoardExpanded ? " board-expanded" : "")
            + (_shotBusy ? " shot-busy" : "")
            + (_galleryBrowse || (_banner != null && !_sessionOver && _playerWonPot) ? " banner-victory" : "")
            + (!_galleryBrowse && _banner != null && !_sessionOver && !_playerWonPot ? " banner-opponent" : "")
            + (_galleryBrowse ? " gallery-browse" : "")
            + (_coachOpen && _coachUseScene ? " coach-open" : "")
            + (_coachOpen && !_coachUseScene ? " coach-panel-only" : "")
            + (_coachOpen && _awaitingHuman ? " coach-live" : "");

        private static string ModeKey(CoachMode mode) => mode switch
        {
            CoachMode.Off => "off",
            CoachMode.Notable => "notable",
            CoachMode.EveryHand => "every",
            _ => "request"
        };

        private void NoteCoachPreviewFromUrl()
        {
            string uri = Nav.Uri ?? string.Empty;
            _coachPreview = uri.Contains("coachpreview=1", StringComparison.OrdinalIgnoreCase);
            if (!_coachPreview) return;
            _coachPreviewKey = uri.Contains("coachkey=1", StringComparison.OrdinalIgnoreCase);
            _coachPreviewHighlight = uri.Contains("coachhighlight=1", StringComparison.OrdinalIgnoreCase);
            _coachPreviewWin = uri.Contains("coachwin=1", StringComparison.OrdinalIgnoreCase);
            _coachPreviewRaiseWin = uri.Contains("coachraisewin=1", StringComparison.OrdinalIgnoreCase);
            _coachPreviewFlushWin = uri.Contains("coachflushwin=1", StringComparison.OrdinalIgnoreCase);
            _coachPreviewCallWin = uri.Contains("coachcallwin=1", StringComparison.OrdinalIgnoreCase);
            _coachPreviewShortCall = uri.Contains("coachshortcall=1", StringComparison.OrdinalIgnoreCase);
            _coachPreviewSeat = CoachPreviewQuery(uri, "coachseat");
            _introStarted = true;
            if (string.IsNullOrEmpty(_playerName))
                _playerName = "Preview";
        }

        private async Task LoadCoachPersistence()
        {
            if (_coachLoaded) return;
            _coachLoaded = true;
            try
            {
                string historyJson = await JS.InvokeAsync<string>("pokerCoachStore.loadHistory");
                if (!string.IsNullOrWhiteSpace(historyJson))
                {
                    CoachHistoryFile file = JsonSerializer.Deserialize<CoachHistoryFile>(historyJson, CoachJson.Options);
                    if (file != null && file.Version == CoachSchema.Version && file.Hands != null)
                    {
                        foreach (CompletedHandRecord hand in file.Hands)
                        {
                            if (hand != null && hand.SchemaVersion == CoachSchema.Version)
                                _coachHistory.Remember(hand);
                        }
                    }
                }

                string metrics = await JS.InvokeAsync<string>("pokerCoachStore.loadMetrics");
                if (!string.IsNullOrEmpty(metrics))
                {
                    foreach (string line in metrics.Split('\n'))
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                            _coachMetrics.Add(line.Trim());
                    }
                    while (_coachMetrics.Count > 200)
                        _coachMetrics.RemoveAt(0);
                }
            }
            catch (Exception ex) when (ex is JSException || ex is JsonException || ex is InvalidOperationException
                                       || ex is FormatException || ex is NotSupportedException)
            {
                // Storage is optional. The in-memory buffer still reviews this sitting.
            }
        }

        private async Task BindCoachEscape()
        {
            if (_coachEscapeBound) return;
            try
            {
                _coachRef ??= DotNetObjectReference.Create(this);
                await JS.InvokeVoidAsync("pokerCoachStore.bindEscape", _coachRef);
                await JS.InvokeVoidAsync("pokerCoachStore.bindAdviceTap");
                _coachEscapeBound = true;
            }
            catch (JSException) { }
            catch (InvalidOperationException) { }
        }

        private void EnsureCoachRecorder()
        {
            if (_isGuest || _game == null) return;
            if (string.IsNullOrEmpty(_coachSessionId) || _coachSessionId == "local")
                _coachSessionId = Guid.NewGuid().ToString("N");
            if (_coachRecorder == null)
            {
                _coachRecorder = new HandReviewRecorder(
                    _coachSessionId, 0, _game.Rules.SmallBlind, _game.Rules.BigBlind, _coachHistory);
            }
        }

        private void BeginCoachSession()
        {
            DismissCoachPresentation();
            PickCoachesForNewGame();
            _coachSessionId = Guid.NewGuid().ToString("N");
            if (_isGuest || _game == null) return;
            if (_coachRecorder == null)
            {
                _coachRecorder = new HandReviewRecorder(
                    _coachSessionId, 0, _game.Rules.SmallBlind, _game.Rules.BigBlind, _coachHistory);
            }
            else
            {
                _coachRecorder.BeginSession(_coachSessionId);
            }
        }

        private void ObserveCoach(PokerEvent evt)
        {
            if (_isGuest || evt == null || _game == null) return;
            EnsureCoachRecorder();
            if (_coachRecorder == null) return;
            var names = new Dictionary<int, string>();
            foreach (var player in _game.Players)
                names[player.Seat] = player.Seat == 0 ? PlayerName : NameOf(player.Seat);
            _coachRecorder.Observe(evt, Round, names);
        }

        private HeroDecisionSnapshot CaptureCoachOffer()
        {
            if (_isGuest || _game == null) return null;
            EnsureCoachRecorder();
            return _coachRecorder?.CaptureOffer(Round, _legal);
        }

        private void AcceptCoachAction(PlayerAction action)
        {
            if (_isGuest || _coachOffer == null) return;
            _coachRecorder?.Accept(_coachOffer, action);
            _coachOffer = null;
        }

        // The review opens only when the player taps Poker Coach Feedback.
        // A finished hand keeps its result window until that tap or NEXT HAND.
        private Task OpenCoachAfterHand() => Task.CompletedTask;

        private void NoteCoachHandReady()
        {
            if (_isGuest || _coachPreview) return;
            CompletedHandRecord hand = ReviewableHand;
            if (hand == null || !hand.Complete) return;
            _ = SaveCoachHistory();
            _ = TrackCoach(CoachAnalytics.Available("local", _coachSessionId, NextSeq(), hand.HandId, ModeKey(_coachMode)));
        }

        public async Task OpenCoachReview()
        {
            if (_isGuest) return;
            if (!_coachPreview && !_galleryBrowse && _awaitingHuman && _banner == null) return;
            if (!_coachPreview && !_galleryBrowse && _game?.Phase == GamePhase.HandInProgress && !_handHasCompleted) return;

            CompletedHandRecord hand = _coachPreview ? _coachPreviewHand : ReviewableHand;
            // The certificate on screen is a specific win. Review that hand,
            // not whichever saved hand happens to reuse its hand number.
            if (!_coachPreview && (_playerWonPot || _galleryBrowse) && ActiveVictoryRecord is { } victory)
            {
                CompletedHandRecord victoryHand = FindHandForVictory(victory);
                if (victoryHand != null)
                    hand = victoryHand;
            }
            if (hand == null || !hand.Complete) return;

            _coachService ??= new HandReviewService();
            _coachShownHand = hand;
            EnsureHandBoardForCoach(hand);
            FillFaces(hand);
            _coachReview = _coachService.Explain(hand);
            if (_playerWonPot || _galleryBrowse)
                PersistVictoryCoachForHand(hand, _coachReview);
            _coachKeyOpen = false;
            _coachKeyTracked = false;
            _coachHighlight = false;
            _coachSceneReason = "";
            _coachModel = null;
            _coachClip = null;
            _coachUseScene = _remote.Count == 0;
            _coach3dOk = _coachUseScene ? (bool?)null : false;
            if (!_coachUseScene)
                _coachSceneReason = "shared-table";
            _coachRequest = _coachFlow.Open(_awaitingNextHand && !_coachPreview, hand.HandId);
            _coachOpenedUtc = DateTime.UtcNow;
            _coachOpen = true;
            _coachFocusPending = true;
            ReplaceCts();
            CancellationToken token = _coachCts.Token;
            bool pending = _coachReview.KeyDecision != null && _coachReview.KeyDecision.ReasonCode == "pending";
            _ = TrackCoach(CoachAnalytics.Opened(
                "local", _coachSessionId, NextSeq(), hand.HandId, ModeKey(_coachMode), !pending));
            StateHasChanged();

            await SyncCoachTableScene(hand);
            if (_coachUseScene)
                await ShowCoachScene(hand, _coachRequest);

            if (!_coachFlow.IsCurrent(_coachRequest) || token.IsCancellationRequested) return;
            DateTime started = DateTime.UtcNow;
            HandReview priced;
            try
            {
                priced = await _coachService.ReviewAsync(
                    hand, SeedFor(hand.HandId), token, DateTime.UtcNow.AddSeconds(CoachAnalysisBudgetSeconds));
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (!_coachFlow.IsCurrent(_coachRequest)) return;
            _coachReview = priced;
            if (_playerWonPot)
                PersistVictoryCoachForHand(hand, priced);
            string code = priced.KeyDecision?.ReasonCode;
            if (code == "equity_unavailable" || code == "cancelled")
            {
                long ms = (long)Math.Max(0, (DateTime.UtcNow - started).TotalMilliseconds);
                _ = TrackCoach(CoachAnalytics.Failed("local", _coachSessionId, NextSeq(), hand.HandId, code, ms));
            }
            StateHasChanged();
            if (_coachPreview)
                await ApplyCoachPreviewChromeAsync();
        }

        public async Task OpenCoachPreview()
        {
            if (_coachPreviewOpened) return;
            _coachPreviewOpened = true;
            if (_coachPreviewRaiseWin)
            {
                _coachPreviewHand = CoachFixtures.TripsRiverValueWin();
            }
            else if (_coachPreviewFlushWin)
            {
                _coachPreviewHand = CoachFixtures.FlushRiverValueWin();
            }
            else if (_coachPreviewShortCall)
            {
                _coachPreviewHand = CoachFixtures.ShortTurnCall();
            }
            else if (_coachPreviewCallWin)
            {
                _coachPreviewHand = CoachFixtures.TripsCallAfterRaiseWin();
                PrepareCoachWinCertificate(_coachPreviewHand);
            }
            else if (_coachPreviewWin)
            {
                _coachPreviewHand = CoachFixtures.PairBeatsHighCard();
                PrepareCoachWinCertificate(_coachPreviewHand);
            }
            else
            {
                _coachPreviewHand = _coachPreviewHighlight
                    ? CoachFixtures.Kicker()
                    : CoachFixtures.FlushOverTwoPair();
            }
            ApplyCoachPreviewSeatName();
            await OpenCoachReview();
        }

        /// <summary>
        /// ?coachpreview=1&amp;coachwin=1 paints Hand Review over a sample
        /// certificate the main player won, so View Certificate can be checked
        /// without playing to a pot.
        /// </summary>
        private void PrepareCoachWinCertificate(CompletedHandRecord hand)
        {
            _playerWonPot = true;
            _sessionOver = false;
            _banner = "YOU WON with a pair.";
            _bannerAmount = hand?.Awards is { Count: > 0 } awards ? awards[0].Amount : 600;
            _bannerReason = null;
            _awaitingNextHand = true;
            if (hand?.FinalBoard is { Count: > 0 })
            {
                _shownBoard.Clear();
                _shownBoard.AddRange(hand.FinalBoard);
            }
            if (hand?.HeroHoleCards is { Count: > 0 })
                RememberShownHand(hand.HeroSeat, hand.HeroHoleCards, true);
        }

        /// <summary>
        /// Hand Review covers the certificate. This puts that plaque back
        /// without dealing the next hand.
        /// </summary>
        public Task ViewVictoryCertificate() => CloseCoach(false);

        // coachseat= names the opponent under the hole cards on ?coachpreview=1,
        // so a long handle such as Frankie Fast-Hand can be checked.
        private static string CoachPreviewQuery(string uri, string key)
        {
            int q = uri.IndexOf('?');
            if (q < 0) return "";
            foreach (string part in uri.Substring(q + 1).Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                if (!part.Substring(0, eq).Equals(key, StringComparison.OrdinalIgnoreCase)) continue;
                return Uri.UnescapeDataString(part.Substring(eq + 1).Replace('+', ' '));
            }
            return "";
        }

        private void ApplyCoachPreviewSeatName()
        {
            if (string.IsNullOrWhiteSpace(_coachPreviewSeat) || _coachPreviewHand?.SeatNames == null) return;
            string name = _coachPreviewSeat.Trim();
            if (name.Length > 24) name = name.Substring(0, 24).Trim();
            var seats = _coachPreviewHand.SeatNames.Keys.Where(seat => seat != _coachPreviewHand.HeroSeat).ToList();
            if (seats.Count == 0) _coachPreviewHand.SeatNames[1] = name;
            else foreach (int seat in seats) _coachPreviewHand.SeatNames[seat] = name;
        }

        /// <summary>
        /// Optional query hooks for QA: coachkey=1 and coachhighlight=1 on
        /// ?coachpreview=1 land in the demo with the panels and rings on.
        /// coachwin=1 uses a hand the main player won and shows View Certificate.
        /// coachraisewin=1 reviews a trips river value bet so the well-done
        /// lesson can be checked without playing the pot.
        /// coachflushwin=1 reviews a flush river value bet so the well-done
        /// line can be checked for "a flush".
        /// coachcallwin=1 reviews a trips win after a turn raise and a river
        /// call, so the review can be checked for crediting those actions.
        /// coachshortcall=1 reviews a weak turn call, so the fold advice can
        /// be checked in plain language.
        /// </summary>
        private async Task ApplyCoachPreviewChromeAsync()
        {
            if (!_coachPreview || !_coachOpen || _coachReview == null) return;
            if (_coachPreviewKey) _coachKeyOpen = true;
            if (_coachPreviewHighlight && CoachCanHighlight)
            {
                _coachHighlight = true;
                StateHasChanged();
                if (_coach3dOk == true)
                {
                    try
                    {
                        await JS.InvokeVoidAsync("pokerCoach.setHighlights", HighlightUrls());
                    }
                    catch (JSException) { }
                    catch (InvalidOperationException) { }
                }
            }
        }

        public async Task CloseCoach(bool nextHand)
        {
            if (!_coachOpen && !_coachFlow.ReviewOpen) return;
            CompletedHandRecord handForResync = _coachShownHand;
            string handId = _coachFlow.OpenedHandId ?? _coachShownHand?.HandId;
            long viewSeconds = ViewSeconds();
            string mode = ModeKey(_coachMode);
            string currentId = _coachRecorder?.LastCompleted?.HandId;
            bool advance = _coachFlow.Close(nextHand && !_coachPreview, _awaitingNextHand, currentId);
            if (_coachPreview) advance = false;
            _coachOpen = false;
            _coach3dOk = null;
            _coachUseScene = false;
            _coachKeyOpen = false;
            _coachHighlight = false;
            _coachShownHand = null;
            _coachBoardFaces.Clear();
            _coachPlayerHands.Clear();
            ReplaceCts();
            await TrackCoach(CoachAnalytics.Closed("local", _coachSessionId, NextSeq(), handId, mode, viewSeconds));
            await HideCoachScene();
            if (advance && !_sessionOver)
                FastForward();
            else if (!advance && !_sessionOver && _banner != null && _sceneReady)
                await PushSceneState(handForResync);
            StateHasChanged();
        }

        [JSInvokable]
        public async Task CloseCoachFromKey()
        {
            if (_coachOpen) await CloseCoach(false);
        }

        public async Task OnCoachKey(KeyboardEventArgs e)
        {
            if (e != null && e.Key == "Escape")
                await CloseCoach(false);
        }

        public Task ToggleKeyDecision()
        {
            _coachKeyOpen = !_coachKeyOpen;
            if (_coachKeyOpen && !_coachKeyTracked)
            {
                _coachKeyTracked = true;
                string code = _coachReview == null ? "none" : _coachReview.LessonKind.ToString();
                _ = TrackCoach(CoachAnalytics.KeyDecision(
                    "local", _coachSessionId, NextSeq(), _coachShownHand?.HandId, code));
            }
            return Task.CompletedTask;
        }

        public async Task ToggleCoachHighlights()
        {
            _coachHighlight = !_coachHighlight;
            // Paint the panel rings before the scene redraw, so a slow or
            // failed WebGL call cannot leave the button on with unmarked cards.
            StateHasChanged();
            if (_coach3dOk == true)
            {
                try
                {
                    await JS.InvokeVoidAsync(
                        "pokerCoach.setHighlights",
                        _coachHighlight ? HighlightUrls() : Array.Empty<string>());
                }
                catch (JSException) { }
                catch (InvalidOperationException) { }
            }
        }

        public async Task FocusCoachPanel()
        {
            if (!_coachFocusPending || !_coachOpen) return;
            try
            {
                await _coachPanelRef.FocusAsync();
                _coachFocusPending = false;
            }
            catch (InvalidOperationException) { }
        }

        private void DismissCoachPresentation()
        {
            bool wasOpen = _coachOpen || _coachFlow.ReviewOpen;
            string handId = _coachFlow.OpenedHandId ?? _coachShownHand?.HandId;
            long viewSeconds = ViewSeconds();
            string mode = ModeKey(_coachMode);
            _coachFlow.Invalidate();
            _coachOpen = false;
            _coach3dOk = null;
            _coachUseScene = false;
            _coachKeyOpen = false;
            _coachHighlight = false;
            _coachShownHand = null;
            _coachBoardFaces.Clear();
            _coachPlayerHands.Clear();
            _coachOffer = null;
            ReplaceCts();
            if (wasOpen)
                _ = TrackCoach(CoachAnalytics.Closed("local", _coachSessionId, NextSeq(), handId, mode, viewSeconds));
            _ = HideCoachScene();
        }

        private async Task ShowCoachScene(CompletedHandRecord hand, int request)
        {
            bool reduced = false;
            try { reduced = await JS.InvokeAsync<bool>("pokerCoachStore.prefersReducedMotion"); }
            catch (JSException) { }
            catch (InvalidOperationException) { }
            if (!_coachFlow.IsCurrent(request)) return;

            CoachSceneResult result;
            try
            {
                result = await JS.InvokeAsync<CoachSceneResult>("pokerCoach.show", CoachPayload(hand, reduced));
            }
            catch (JSException)
            {
                result = new CoachSceneResult { ok = false, reason = "scene-not-ready" };
            }
            catch (InvalidOperationException)
            {
                result = new CoachSceneResult { ok = false, reason = "scene-not-ready" };
            }
            if (!_coachFlow.IsCurrent(request)) return;
            _coach3dOk = result != null && result.ok;
            _coachSceneReason = result?.reason ?? "";
            _coachModel = result?.model;
            _coachClip = result?.clip;
            if (_coach3dOk == true && _coachHighlight)
            {
                try { await JS.InvokeVoidAsync("pokerCoach.setHighlights", HighlightUrls()); }
                catch (JSException) { }
            }
            StateHasChanged();
        }

        private object CoachPayload(CompletedHandRecord hand, bool reduced)
        {
            string[] board = hand?.FinalBoard?.Select(SceneCardImage).ToArray() ?? Array.Empty<string>();
            string[] hero = hand?.HeroHoleCards?.Select(SceneCardImage).ToArray() ?? Array.Empty<string>();
            var revealed = new List<string[]>();
            if (hand?.RevealedHands != null)
            {
                foreach (RevealedHand shown in hand.RevealedHands)
                {
                    if (shown == null || shown.Seat == hand.HeroSeat || shown.HoleCards == null) continue;
                    revealed.Add(shown.HoleCards.Select(SceneCardImage).ToArray());
                }
            }
            return new
            {
                board,
                hero,
                revealed,
                highlights = _coachHighlight ? HighlightUrls() : Array.Empty<string>(),
                reducedMotion = reduced
            };
        }

        private string[] HighlightUrls()
        {
            if (_coachReview?.HighlightCodes == null) return Array.Empty<string>();
            var urls = new List<string>();
            foreach (string code in _coachReview.HighlightCodes)
            {
                try { urls.Add(SceneCardImage(Card.Parse(code))); }
                catch (FormatException) { }
            }
            return urls.ToArray();
        }

        /// <summary>
        /// The recorder usually has the full runout, but when many events land
        /// at once (all-in) or the UI paced behind the engine, copy the public
        /// board from what the table already showed or from the finished round.
        /// </summary>
        private void EnsureHandBoardForCoach(CompletedHandRecord hand)
        {
            if (hand == null) return;
            if (hand.FinalBoard.Count >= 5) return;

            if (_shownBoard.Count > hand.FinalBoard.Count)
            {
                hand.FinalBoard.Clear();
                hand.FinalBoard.AddRange(_shownBoard);
                return;
            }

            if (_game?.Phase != GamePhase.HandInProgress
                && hand.HandId == _coachRecorder?.LastFinished?.HandId
                && Round?.Board is { Count: > 0 } live
                && live.Count > hand.FinalBoard.Count)
            {
                hand.FinalBoard.Clear();
                hand.FinalBoard.AddRange(live);
            }

            if (hand.FinalBoard.Count < 5 && hand.WonByFolds && Round != null)
                CoachBoardRunout.CompleteForCoach(hand, Round);
        }

        private async Task SyncCoachTableScene(CompletedHandRecord hand)
        {
            if (!_sceneReady || hand == null) return;
            if (hand.FinalBoard.Count > _shownBoard.Count)
            {
                _shownBoard.Clear();
                _shownBoard.AddRange(hand.FinalBoard);
            }
            await PushSceneState(hand);
        }

        private void FillFaces(CompletedHandRecord hand)
        {
            _coachBoardFaces.Clear();
            _coachPlayerHands.Clear();
            if (hand == null) return;
            AddFaces(_coachBoardFaces, hand.FinalBoard);

            var seats = new SortedSet<int>();
            if (hand.HeroHoleCards != null && hand.HeroHoleCards.Count > 0)
                seats.Add(hand.HeroSeat);
            if (hand.RevealedHands != null)
            {
                foreach (RevealedHand shown in hand.RevealedHands)
                {
                    if (shown == null || shown.HoleCards == null || shown.HoleCards.Count == 0) continue;
                    seats.Add(shown.Seat);
                }
            }

            foreach (int seat in seats)
            {
                IReadOnlyList<Card> holes = seat == hand.HeroSeat
                    ? hand.HeroHoleCards
                    : hand.RevealedHands?.FirstOrDefault(s => s != null && s.Seat == seat)?.HoleCards;
                if (holes == null || holes.Count == 0) continue;
                var faces = new List<CoachCardFace>();
                AddFaces(faces, holes);
                if (faces.Count == 0) continue;
                _coachPlayerHands.Add(new CoachPlayerHand
                {
                    Label = CoachSeatLabel(hand, seat),
                    Faces = faces
                });
            }
        }

        private string CoachSeatLabel(CompletedHandRecord hand, int seat)
        {
            if (seat == hand.HeroSeat)
                return PlayerName;
            if (hand.SeatNames != null && hand.SeatNames.TryGetValue(seat, out string saved) && !string.IsNullOrEmpty(saved))
                return saved;
            return NameOf(seat);
        }

        private void AddFaces(List<CoachCardFace> target, IReadOnlyList<Card> cards)
        {
            if (cards == null || cards.Count == 0) return;
            foreach (Card card in cards)
            {
                target.Add(new CoachCardFace
                {
                    Src = CardImage(card),
                    Alt = SpokenCard(card),
                    Code = BestFiveCards.Code(card),
                });
            }
        }

        private string CoachHot(string code)
        {
            if (!_coachHighlight || string.IsNullOrEmpty(code) || _coachReview?.HighlightCodes == null)
                return null;
            foreach (string highlight in _coachReview.HighlightCodes)
            {
                if (string.Equals(highlight, code, StringComparison.OrdinalIgnoreCase))
                    return "hot";
            }
            return null;
        }

        private RenderFragment CoachHighlighted(string text) => builder =>
        {
            if (string.IsNullOrEmpty(text))
                return;

            if (!_coachHighlight
                || _coachReview?.HighlightCodes == null
                || _coachReview.HighlightCodes.Count == 0)
            {
                builder.AddContent(0, text);
                return;
            }

            IReadOnlyList<CoachHighlightMarkup.TextSegment> segments =
                CoachHighlightMarkup.Segment(text, _coachReview.HighlightCodes);
            int seq = 0;
            foreach (CoachHighlightMarkup.TextSegment segment in segments)
            {
                if (segment.Highlight)
                {
                    builder.OpenElement(seq++, "mark");
                    builder.AddAttribute(seq++, "class", "coach-hot-text");
                    builder.AddContent(seq++, segment.Text);
                    builder.CloseElement();
                }
                else
                {
                    builder.AddContent(seq++, segment.Text);
                }
            }
        };

        private static string SpokenCard(Card card) => card.Rank + " of " + card.Suit;

        private static string CoachPct(double? share)
        {
            if (!share.HasValue) return "not available";
            return Math.Round(share.Value * 100).ToString(CultureInfo.InvariantCulture) + "%";
        }

        private static string CoachChips(double? ev)
        {
            if (!ev.HasValue) return "not available";
            long rounded = (long)Math.Round(ev.Value);
            return rounded > 0 ? "+" + rounded.ToString(CultureInfo.InvariantCulture) : rounded.ToString(CultureInfo.InvariantCulture);
        }

        private async Task SaveCoachHistory()
        {
            try
            {
                var file = new CoachHistoryFile
                {
                    Version = CoachSchema.Version,
                    Hands = _coachHistory.Hands.ToList()
                };
                string json = JsonSerializer.Serialize(file, CoachJson.Options);
                await JS.InvokeVoidAsync("pokerCoachStore.saveHistory", json);
            }
            catch (JSException) { }
            catch (InvalidOperationException) { }
        }

        private async Task TrackCoach(AnalyticsEvent evt)
        {
            if (evt == null) return;
            _coachMetrics.Add(AnalyticsJson.Serialize(evt));
            while (_coachMetrics.Count > 200)
                _coachMetrics.RemoveAt(0);
            try
            {
                await JS.InvokeVoidAsync("pokerCoachStore.saveMetrics", string.Join("\n", _coachMetrics));
            }
            catch (JSException) { }
            catch (InvalidOperationException) { }
        }

        private async Task HideCoachScene()
        {
            try { await JS.InvokeVoidAsync("pokerCoach.hide"); }
            catch (JSException) { }
            catch (InvalidOperationException) { }
        }

        private void ReplaceCts()
        {
            try { _coachCts.Cancel(); }
            catch (ObjectDisposedException) { }
            _coachCts.Dispose();
            _coachCts = new CancellationTokenSource();
        }

        private long NextSeq() => ++_coachSeq;

        private long ViewSeconds()
        {
            if (_coachOpenedUtc == default) return 0;
            double seconds = (DateTime.UtcNow - _coachOpenedUtc).TotalSeconds;
            if (seconds < 0) return 0;
            if (seconds > 36000) return 36000;
            return (long)seconds;
        }

        private static int SeedFor(string handId)
        {
            unchecked
            {
                int hash = 23;
                if (!string.IsNullOrEmpty(handId))
                {
                    foreach (char c in handId)
                        hash = hash * 31 + c;
                }
                if (hash == 0) hash = 1;
                return hash;
            }
        }

        private bool CanReviewVictoryRecord(VictoryWinRecord record) =>
            !_isGuest
            && !_coachPreview
            && !_coachOpen
            && FindHandForVictory(record) != null;

        private CompletedHandRecord FindHandForVictory(VictoryWinRecord snap)
        {
            if (snap == null) return null;
            var candidates = new List<CompletedHandRecord>();
            if (_coachRecorder?.LastFinished is { Complete: true } last)
                candidates.Add(last);
            foreach (CompletedHandRecord hand in _coachHistory.Hands)
                candidates.Add(hand);
            return VictoryCoachAlignment.FindMatchingHand(
                snap.handNumber,
                snap.coachHandId,
                snap.holeCards,
                snap.boardCards,
                snap.headline,
                candidates);
        }

        private VictoryWinRecord FindVictoryRecordForHand(CompletedHandRecord hand)
        {
            if (hand == null) return null;
            if (_playerWonPot && ActiveVictoryRecord is { } active && VictoryRowMatchesHand(active, hand))
                return active;
            VictoryWinRecord found = null;
            foreach (VictoryWinRecord row in _winGallery)
            {
                if (VictoryRowMatchesHand(row, hand))
                    found = row;
            }
            return found;
        }

        private static bool VictoryRowMatchesHand(VictoryWinRecord row, CompletedHandRecord hand)
        {
            if (row == null || hand == null || !hand.Complete) return false;
            if (!VictoryCoachAlignment.HoleAndBoardMatch(row.holeCards, row.boardCards, hand))
                return false;
            if (row.handNumber != hand.HandNumber
                && !VictoryCoachAlignment.SameHand(row.coachHandId, hand.HandId))
                return false;
            HandReview review = HandOutcomeExplainer.Build(hand);
            return VictoryCoachAlignment.CopyAgrees(row.headline, review.Heading, review.WhyWon);
        }

        private static void ApplyCoachToVictoryRecord(VictoryWinRecord row, HandReview review)
        {
            if (row == null || review == null) return;
            if (!VictoryCoachAlignment.CopyAgrees(row.headline, review.Heading, review.WhyWon))
                return;
            if (!string.IsNullOrEmpty(row.coachHandId)
                && !string.IsNullOrEmpty(review.HandId)
                && !VictoryCoachAlignment.SameHand(row.coachHandId, review.HandId)
                && VictoryCoachAlignment.CopyAgrees(row.headline, row.coachHeading, row.coachWhyWon)
                && !string.IsNullOrWhiteSpace(row.coachWhyWon))
                return;
            if (!string.IsNullOrEmpty(review.HandId))
                row.coachHandId = review.HandId;
            row.coachHeading = review.Heading ?? "";
            row.coachWhyWon = review.WhyWon ?? "";
            // The plaque does not print why the pot was won. That note, and
            // the lesson (including the priced-call line "Reading the price
            // you were offered."), stay in the Poker Coach panel. The heading
            // and why-you-won copy stay on the record so a saved win still
            // matches its review.
            row.coachLesson = "";
        }

        private void TryAttachCoachSnapshot(VictoryWinRecord snap)
        {
            CompletedHandRecord hand = FindHandForVictory(snap);
            if (hand == null) return;
            _coachService ??= new HandReviewService();
            ApplyCoachToVictoryRecord(snap, _coachService.Explain(hand));
        }

        private void StampVictoryIdentity(VictoryWinRecord snap)
        {
            CompletedHandRecord last = _coachRecorder?.LastFinished;
            if (last == null || !last.Complete || last.HandNumber != snap.handNumber) return;
            if (!VictoryCoachAlignment.HoleAndBoardMatch(snap.holeCards, snap.boardCards, last)) return;
            snap.coachHandId = last.HandId;
        }

        /// <summary>
        /// Certificates already saved may carry a review from a different hand.
        /// Replace that copy when the real hand is still on file, and drop it
        /// when it contradicts the headline.
        /// </summary>
        private bool RepairVictoryCoachCopy()
        {
            bool changed = false;
            foreach (VictoryWinRecord row in _winGallery)
            {
                if (row == null) continue;
                if (VictoryCoachAlignment.CopyAgrees(row.headline, row.coachHeading, row.coachWhyWon))
                    continue;
                CompletedHandRecord hand = FindHandForVictory(row);
                if (hand == null)
                {
                    row.coachHeading = "";
                    row.coachWhyWon = "";
                    row.coachLesson = "";
                    if (!string.IsNullOrEmpty(row.coachHandId))
                        row.coachHandId = "";
                    changed = true;
                    continue;
                }
                _coachService ??= new HandReviewService();
                ApplyCoachToVictoryRecord(row, _coachService.Explain(hand));
                changed = true;
            }
            return changed;
        }

        private void PersistVictoryCoachForHand(CompletedHandRecord hand, HandReview review)
        {
            VictoryWinRecord row = FindVictoryRecordForHand(hand);
            if (row == null || review == null) return;
            ApplyCoachToVictoryRecord(row, review);
            _ = PersistWinGallery();
        }

        public void Dispose()
        {
            try { _coachCts.Cancel(); }
            catch (ObjectDisposedException) { }
            _coachCts.Dispose();
            _coachRef?.Dispose();
        }

        private sealed class CoachCardFace
        {
            public string Src;
            public string Alt;
            public string Code;
        }

        private sealed class CoachPlayerHand
        {
            public string Label;
            public List<CoachCardFace> Faces;
        }

        private sealed class CoachSceneResult
        {
            public bool ok { get; set; }
            public string reason { get; set; }
            public string model { get; set; }
            public string clip { get; set; }
        }
    }
}
