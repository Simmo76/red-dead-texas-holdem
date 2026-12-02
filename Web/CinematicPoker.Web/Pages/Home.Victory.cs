using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Players;
using CinematicPoker.Engine.Poker;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CinematicPoker.Web.Pages
{
    /// <summary>
    /// Table-win plaque. Live totals stay on the session (stack, hand
    /// count, rivals, biggest pot). Bitmap art, when present, is served
    /// from wwwroot/img/victory and never from the network.
    /// </summary>
    public partial class Home
    {
        private const string VictoryRoot = "img/victory/";
        private const double WinningsPillHeight = 96;
        private const double StatPillHeight = 74;

        [Inject] private HttpClient Http { get; set; }

        private bool _victoryAssetsProbed;
        private bool _victoryPackCards;
        private bool _victoryBackground;
        private bool _victoryBanner;
        private bool _victoryDivider;
        private bool _victoryRides;
        private bool _victorySample;
        private int _victorySampleHands;
        private int _victorySampleRivals;
        private readonly List<Card> _victoryCards = new List<Card>();
        private readonly List<VictoryRosterEntry> _victoryRoster = new List<VictoryRosterEntry>();
        private readonly Dictionary<char, VictoryGlyphMetric> _titleGlyphs = new Dictionary<char, VictoryGlyphMetric>();
        private readonly Dictionary<char, VictoryGlyphMetric> _moneyGlyphs = new Dictionary<char, VictoryGlyphMetric>();
        private VictoryPillSlice _winningsSlice;
        private VictoryPillSlice _statSlice;

        private int VictoryHandCount =>
            _victorySample ? _victorySampleHands : (_game?.HandNumber ?? 0);

        private int VictoryRivalCount =>
            _victorySample
                ? _victorySampleRivals
                : (_game == null ? 0 : Math.Max(0, _game.Players.Count - 1));

        private string VictoryHandsLabel => VictoryHandCount == 1 ? "HAND" : "HANDS";

        private string VictoryRivalsLabel => VictoryRivalCount == 1 ? "RIVAL BUSTED" : "RIVALS BUSTED";

        private string VictoryCardsLabel
        {
            get
            {
                if (_victoryCards.Count == 0) return null;
                var names = new string[_victoryCards.Count];
                for (int i = 0; i < _victoryCards.Count; i++)
                    names[i] = VictoryScreen.SpokenName(_victoryCards[i]);
                return "Winning cards: " + string.Join(", ", names);
            }
        }

        private bool ShowVictoryRoster => _victoryRoster.Count > 0;

        private string VictoryRosterLabel
        {
            get
            {
                if (_victoryRoster.Count == 0) return null;
                var names = new string[_victoryRoster.Count];
                for (int i = 0; i < _victoryRoster.Count; i++)
                    names[i] = _victoryRoster[i].Name;
                return VictoryScreen.RosterLabel(names);
            }
        }

        private bool ShowBiggestPot => _biggestPotWon > 0;

        private string VictoryCardSrc(Card card) =>
            _victoryPackCards
                ? VictoryRoot + "cards/" + VictoryScreen.AssetCode(card) + ".png"
                : CardImage(card);

        private void SnapshotVictoryCards()
        {
            _victorySample = false;
            _victoryCards.Clear();
            IReadOnlyList<Card> hole = HoleCardsOf(0);
            if (hole == null || hole.Count == 0)
            {
                ShowdownRow row = _showdownView.Find(r => r.Seat == 0);
                if (row?.Cards != null && row.Cards.Count > 0)
                    hole = row.Cards;
            }
            IReadOnlyList<Card> five = VictoryScreen.BestFive(hole, _shownBoard);
            if (five.Count > 0)
                _victoryCards.AddRange(five);
        }

        /// <summary>
        /// Freeze the seated handles onto the plaque. Live DisplayName can
        /// still change if a friend renames mid-overlay; the roster should
        /// name the table that was cleaned out.
        /// </summary>
        private void SnapshotVictoryRoster()
        {
            _victoryRoster.Clear();
            if (_game == null) return;
            int winnerSeat = -1;
            if (_humanWon && _game.Human != null)
                winnerSeat = _game.Human.Seat;
            else if (_game.AlivePlayers.Count == 1)
                winnerSeat = _game.AlivePlayers[0].Seat;
            foreach (PokerPlayer player in _game.Players)
            {
                string name = DisplayName(player);
                if (string.IsNullOrWhiteSpace(name)) continue;
                _victoryRoster.Add(new VictoryRosterEntry
                {
                    Name = name.Trim(),
                    IsWinner = player.Seat == winnerSeat
                });
            }
        }

        private void ClearVictoryCards()
        {
            _victoryCards.Clear();
            _victoryRoster.Clear();
        }

        private sealed class VictoryRosterEntry
        {
            public string Name { get; set; }
            public bool IsWinner { get; set; }
        }

        private bool UseGlyphs(IReadOnlyDictionary<char, VictoryGlyphMetric> metrics, string text)
        {
            if (metrics == null || metrics.Count == 0 || string.IsNullOrEmpty(text))
                return false;
            return !VictoryScreen.Layout(text, metrics, 0, 0).AllFallback;
        }

        private string GlyphFitStyle(IReadOnlyDictionary<char, VictoryGlyphMetric> metrics, string text)
        {
            VictoryGlyphLine line = VictoryScreen.Layout(text, metrics, 0, 0);
            return string.Format(
                CultureInfo.InvariantCulture,
                "--src-w:{0:0.###};--src-h:{1:0.###}",
                line.SourceWidth,
                line.SourceHeight);
        }

        private IReadOnlyList<VictoryGlyphPlacement> GlyphPlacements(
            IReadOnlyDictionary<char, VictoryGlyphMetric> metrics, string text) =>
            VictoryScreen.Layout(text, metrics, 0, 0).Placements;

        private static string GlyphPlacementStyle(VictoryGlyphPlacement placement)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "left:{0:0.###}px;top:{1:0.###}px;width:{2:0.###}px;height:{3:0.###}px;font-size:{3:0.###}px",
                placement.X,
                placement.Y,
                placement.Width,
                placement.Height);
        }

        private string TitleGlyphUrl(VictoryGlyphPlacement placement) =>
            VictoryRoot + "title_glyphs/" + placement.File;

        private string MoneyGlyphUrl(VictoryGlyphPlacement placement) =>
            VictoryRoot + "money_glyphs/" + placement.File;

        private string WinningsPillStyle => PillStyle(_winningsSlice, WinningsPillHeight);

        private string StatPillStyle => PillStyle(_statSlice, StatPillHeight);

        private static string PillStyle(VictoryPillSlice slice, double height)
        {
            if (!slice.IsReady)
                return string.Format(CultureInfo.InvariantCulture, "--pill-h:{0:0.#}px", height);
            VictoryScreen.PillCaps(slice.LeftWidth, slice.RightWidth, slice.SourceHeight, height, out double left, out double right);
            return string.Format(
                CultureInfo.InvariantCulture,
                "--pill-h:{0:0.#}px;--cap-l:{1:0.##}px;--cap-r:{2:0.##}px",
                height,
                left,
                right);
        }

        private async Task EnsureVictoryAssetsAsync()
        {
            if (_victoryAssetsProbed || Http == null)
                return;
            _victoryAssetsProbed = true;
            try
            {
                _victoryBackground = await VictoryFileExists(VictoryRoot + "ui/background.png");
                _victoryBanner = await VictoryFileExists(VictoryRoot + "ui/winner_takes_all.png");
                _victoryDivider = await VictoryFileExists(VictoryRoot + "ui/title_divider.png");
                _victoryRides = await VictoryFileExists(VictoryRoot + "ui/rides_off_with.png");
                _victoryPackCards = await VictoryFileExists(VictoryRoot + "cards/AS.png");
                await LoadGlyphs(VictoryRoot + "title_glyphs/metrics.json", _titleGlyphs);
                await LoadGlyphs(VictoryRoot + "money_glyphs/metrics.json", _moneyGlyphs);
                _winningsSlice = await LoadSlice(VictoryRoot + "ui/winnings_pill_slices/slice.json");
                _statSlice = await LoadSlice(VictoryRoot + "ui/stat_pill_slices/slice.json");
                await PreloadVictoryChrome();
            }
            catch (Exception)
            {
                // Missing art keeps the serif plaque. Gameplay must not depend on it.
            }
            StateHasChanged();
        }

        private async Task<bool> VictoryFileExists(string relative)
        {
            try
            {
                using HttpResponseMessage response = await Http.GetAsync(relative);
                return response.IsSuccessStatusCode;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private async Task LoadGlyphs(string relative, Dictionary<char, VictoryGlyphMetric> into)
        {
            try
            {
                using HttpResponseMessage response = await Http.GetAsync(relative);
                if (!response.IsSuccessStatusCode)
                    return;
                string json = await response.Content.ReadAsStringAsync();
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("glyphs", out JsonElement glyphs))
                    root = glyphs;
                if (root.ValueKind != JsonValueKind.Object)
                    return;
                foreach (JsonProperty prop in root.EnumerateObject())
                {
                    if (prop.Name.Length != 1 || prop.Value.ValueKind != JsonValueKind.Object)
                        continue;
                    into[prop.Name[0]] = new VictoryGlyphMetric
                    {
                        File = JsonString(prop.Value, "file"),
                        Width = JsonInt(prop.Value, "width"),
                        Height = JsonInt(prop.Value, "height"),
                        Advance = JsonInt(prop.Value, "advance"),
                        OffsetY = JsonInt(prop.Value, "offsetY"),
                        Baseline = JsonInt(prop.Value, "baseline")
                    };
                }
            }
            catch (Exception)
            {
                into.Clear();
            }
        }

        private async Task<VictoryPillSlice> LoadSlice(string relative)
        {
            try
            {
                using HttpResponseMessage response = await Http.GetAsync(relative);
                if (!response.IsSuccessStatusCode)
                    return default;
                string json = await response.Content.ReadAsStringAsync();
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;
                int height = JsonInt(root, "sourceHeight");
                if (height == 0)
                    height = JsonInt(root, "height");
                int left = JsonInt(root, "leftWidth");
                if (left == 0)
                    left = JsonInt(root, "left");
                int right = JsonInt(root, "rightWidth");
                if (right == 0)
                    right = JsonInt(root, "right");
                return new VictoryPillSlice
                {
                    SourceHeight = height,
                    LeftWidth = left,
                    RightWidth = right
                };
            }
            catch (Exception)
            {
                return default;
            }
        }

        private async Task PreloadVictoryChrome()
        {
            var urls = new List<string>();
            if (_victoryBackground) urls.Add(VictoryRoot + "ui/background.png");
            if (_victoryBanner) urls.Add(VictoryRoot + "ui/winner_takes_all.png");
            if (_victoryDivider) urls.Add(VictoryRoot + "ui/title_divider.png");
            if (_victoryRides) urls.Add(VictoryRoot + "ui/rides_off_with.png");
            if (_winningsSlice.IsReady)
            {
                urls.Add(VictoryRoot + "ui/winnings_pill_slices/left.png");
                urls.Add(VictoryRoot + "ui/winnings_pill_slices/middle.png");
                urls.Add(VictoryRoot + "ui/winnings_pill_slices/right.png");
            }
            if (_statSlice.IsReady)
            {
                urls.Add(VictoryRoot + "ui/stat_pill_slices/left.png");
                urls.Add(VictoryRoot + "ui/stat_pill_slices/middle.png");
                urls.Add(VictoryRoot + "ui/stat_pill_slices/right.png");
            }
            AddGlyphUrls(urls, _titleGlyphs, VictoryRoot + "title_glyphs/");
            AddGlyphUrls(urls, _moneyGlyphs, VictoryRoot + "money_glyphs/");
            if (urls.Count == 0)
                return;
            try { await JS.InvokeVoidAsync("pokerVictoryPreload", urls); }
            catch (JSException) { }
            catch (InvalidOperationException) { }
        }

        private static void AddGlyphUrls(
            List<string> urls,
            Dictionary<char, VictoryGlyphMetric> metrics,
            string folder)
        {
            foreach (VictoryGlyphMetric metric in metrics.Values)
            {
                if (metric != null && !string.IsNullOrEmpty(metric.File))
                    urls.Add(folder + metric.File);
            }
        }

        private static string JsonString(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
                return null;
            return value.GetString();
        }

        private static int JsonInt(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value))
                return 0;
            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int n))
                return n;
            return 0;
        }

        /// <summary>
        /// Bitmap line when the glyph pack can draw at least one character.
        /// The full string stays in a visually hidden node; sprites are decorative.
        /// </summary>
        private RenderFragment GlyphOrText(
            string text,
            IReadOnlyDictionary<char, VictoryGlyphMetric> metrics,
            string textClass,
            bool money) => builder =>
        {
            int seq = 0;
            builder.OpenElement(seq++, "div");
            builder.AddAttribute(seq++, "class", "win-copy");
            if (!UseGlyphs(metrics, text))
            {
                builder.OpenElement(seq++, "div");
                builder.AddAttribute(seq++, "class", textClass);
                builder.AddContent(seq++, text);
                builder.CloseElement();
            }
            else
            {
                builder.OpenElement(seq++, "div");
                builder.AddAttribute(seq++, "class", "vg-fit " + textClass);
                builder.AddAttribute(seq++, "style", GlyphFitStyle(metrics, text));
                builder.OpenElement(seq++, "div");
                builder.AddAttribute(seq++, "class", "vg-line");
                builder.AddAttribute(seq++, "aria-hidden", "true");
                foreach (VictoryGlyphPlacement placement in GlyphPlacements(metrics, text))
                {
                    if (placement.Decorative)
                    {
                        builder.OpenElement(seq++, "img");
                        builder.AddAttribute(seq++, "src", money ? MoneyGlyphUrl(placement) : TitleGlyphUrl(placement));
                        builder.AddAttribute(seq++, "alt", "");
                        builder.AddAttribute(seq++, "style", GlyphPlacementStyle(placement));
                        builder.CloseElement();
                    }
                    else if (placement.Fallback)
                    {
                        builder.OpenElement(seq++, "span");
                        builder.AddAttribute(seq++, "class", "vg-fallback");
                        builder.AddAttribute(seq++, "style", GlyphPlacementStyle(placement));
                        builder.AddContent(seq++, placement.Character.ToString());
                        builder.CloseElement();
                    }
                }
                builder.CloseElement();
                builder.CloseElement();
                builder.OpenElement(seq++, "span");
                builder.AddAttribute(seq++, "class", "visually-hidden");
                builder.AddContent(seq++, text);
                builder.CloseElement();
            }
            builder.CloseElement();
        };
    }
}
