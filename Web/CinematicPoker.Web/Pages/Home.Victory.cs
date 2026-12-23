using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using CinematicPoker.Engine.Coaching;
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
        private bool _victoryCageExit;
        private bool _victorySample;
        private int _victorySampleHands;
        private int _victorySampleRivals;
        private string[] _victorySampleTableNames;
        private readonly List<Card> _victoryCards = new List<Card>();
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

        private string VictoryRivalsLabel => VictoryRivalCount == 1 ? "RIVAL" : "RIVALS";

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

        private bool ShowBiggestPot => _biggestPotWon > 0;

        // Saloon winners ride off. Cage winners leave the octagon on foot.
        private bool VictoryOctagonHaul => _tableScene == "street";

        private bool VictoryHaulArtReady => VictoryOctagonHaul ? _victoryCageExit : _victoryRides;

        private string VictoryHaulArt => VictoryOctagonHaul
            ? VictoryRoot + "ui/exits_the_cage_with.png"
            : VictoryRoot + "ui/rides_off_with.png";

        private string VictoryHaulSpoken => VictoryOctagonHaul ? "Exits the cage with" : "Rides off with";

        private string VictoryHaulFallback => VictoryOctagonHaul ? "EXITS THE CAGE WITH" : "RIDES OFF WITH";

        private IReadOnlyList<string> VictoryTableNameLines => FormatVictoryTableLines(VictoryTableRoster());

        private IReadOnlyList<string> VictoryTableRoster()
        {
            if (_victorySample && _victorySampleTableNames is { Length: > 0 })
                return _victorySampleTableNames;
            if (_game == null)
                return Array.Empty<string>();
            var names = new List<string>(Roster.Length);
            for (int seat = 1; seat <= Roster.Length; seat++)
                names.Add(NameOf(seat));
            return names;
        }

        /// <summary>Two centered lines with middle dots, matching the plaque mock.</summary>
        private static IReadOnlyList<string> FormatVictoryTableLines(IReadOnlyList<string> names)
        {
            if (names == null || names.Count == 0)
                return Array.Empty<string>();
            if (names.Count <= 3)
                return new[] { string.Join(" \u00b7 ", names) };
            int firstLine = (names.Count + 1) / 2;
            return new[]
            {
                string.Join(" \u00b7 ", names.Take(firstLine)),
                string.Join(" \u00b7 ", names.Skip(firstLine)),
            };
        }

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

        private void ClearVictoryCards() => _victoryCards.Clear();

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
                _victoryCageExit = await VictoryFileExists(VictoryRoot + "ui/exits_the_cage_with.png");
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
            if (_victoryCageExit) urls.Add(VictoryRoot + "ui/exits_the_cage_with.png");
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
