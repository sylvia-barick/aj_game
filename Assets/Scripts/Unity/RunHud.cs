using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RelicStack
{
    /// Builds the run UI at runtime and keeps it in sync with RunManager.
    /// Text is set in Inter (SIL Open Font License, see Assets/Resources/Fonts). Panels are solid rectangles with
    /// sharp corners, so the track never shows through them.
    public sealed class RunHud : MonoBehaviour
    {
        private static readonly Color Ink = new Color(0.051f, 0.059f, 0.078f, 1f);
        private static readonly Color Edge = new Color(0.165f, 0.184f, 0.227f, 1f);
        private static readonly Color Accent = new Color(0.949f, 0.757f, 0.306f, 1f);
        private static readonly Color Muted = new Color(0.604f, 0.639f, 0.698f, 1f);
        private static readonly Color Paper = new Color(0.961f, 0.969f, 0.980f, 1f);

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopCentre = new Vector2(0.5f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);

        private const string FontPath = "Fonts/Inter-Regular";
        private const float PowerLineHeight = 40f;

        private static Sprite _disc;
        private static Sprite _pill;

        private RunManager _manager;
        private Font _font;
        private Text _stats;
        private Text _combo;
        private Text _missions;
        private Text _powers;
        private Text _coins;
        private Text _abilityLabel;
        private Text _itemLabel;
        private GameObject _revivePanel;
        private GameObject _resultsPanel;
        private Text _resultLabels;
        private Text _resultValues;
        private Text _resultMissionTitles;
        private Text _resultMissionStatus;
        private Text _resultAchHeader;
        private Text _resultAchList;
        private bool _resultsBuilt;

        private RunManager Manager
        {
            get
            {
                if (_manager == null) _manager = FindAnyObjectByType<RunManager>();
                return _manager;
            }
        }

        private void Awake()
        {
            _font = Resources.Load<Font>(FontPath);
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildEventSystem();
            Transform canvas = BuildCanvas();

            _stats = MakeText(canvas, TopLeft, TopLeft, new Vector2(40f, -40f), new Vector2(640f, 260f), 40, TextAnchor.UpperLeft);
            _combo = MakeText(canvas, TopCentre, TopCentre, new Vector2(0f, -330f), new Vector2(900f, 150f), 56, TextAnchor.UpperCenter);
            _missions = MakeText(canvas, TopRight, TopRight, new Vector2(-40f, -40f), new Vector2(560f, 300f), 30, TextAnchor.UpperRight);
            _powers = MakeText(canvas, TopRight, TopRight, new Vector2(-40f, -40f), new Vector2(560f, 200f), 32, TextAnchor.UpperRight);
            BuildCoinCounter(canvas);

            _abilityLabel = MakeButton(canvas, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 40f),
                                       new Vector2(320f, 170f), "Ability", () =>
                                       {
                                           if (Manager != null) Manager.UseAbility();
                                       });
            _itemLabel = MakeButton(canvas, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 40f),
                                    new Vector2(320f, 170f), "Item", () =>
                                    {
                                        if (Manager != null) Manager.UseItem();
                                    });

            BuildRevivePanel(canvas);
            BuildResultsPanel(canvas);
        }

        /// The power-ups running right now, with the seconds left. Empty when none are running.
        public static string[] ActivePowerUps(RunSession s)
        {
            var lines = new List<string>(3);
            if (s.SuperShoesActive) lines.Add(PowerLine(PowerUpType.SuperShoes, s.SuperShoesTime));
            if (s.GoldRushActive) lines.Add(PowerLine(PowerUpType.GoldRush, s.GoldRushTime));
            if (s.GuardianFrozen) lines.Add(PowerLine(PowerUpType.Freeze, s.FreezeTime));
            return lines.ToArray();
        }

        private static string PowerLine(PowerUpType type, float secondsLeft)
        {
            return Elements.ItemName(type) + "  " + Mathf.Ceil(secondsLeft) + "s";
        }

        private void Update()
        {
            RunManager m = Manager;
            if (m == null || m.Session == null) return;
            RunSession s = m.Session;

            _revivePanel.SetActive(m.State == GameState.ReviveOffer);
            _resultsPanel.SetActive(m.State == GameState.Over);
            ShowOnlyCoinCounter(m.State == GameState.Running);

            _stats.text = "Distance " + s.Distance.ToString("0") + " m\n"
                        + "Score " + s.Score.ToString("N0") + "\n"
                        + "Stack " + s.Carried.Count + " relics  x" + s.StackMultiplier.ToString("0.0") + "\n"
                        + "Guardian [" + GapBars(m.GuardianGap) + "]";

            _combo.text = s.Combo.Count > 0
                ? "COMBO " + s.Combo.Count + "  x" + s.Combo.Multiplier.ToString("0.00")
                  + (s.Combo.Tier == ComboTier.None ? "" : "\n" + s.Combo.Tier.ToString().ToUpper())
                : "";

            _missions.text = MissionLines(s);
            _coins.text = s.RelicsCollected.ToString("N0");

            string[] powers = ActivePowerUps(s);
            _powers.text = string.Join("\n", powers);
            // The missions list moves down while power-ups show, so the two never overlap.
            float powerHeight = powers.Length > 0 ? powers.Length * PowerLineHeight + 20f : 0f;
            _missions.rectTransform.anchoredPosition = new Vector2(-40f, -40f - powerHeight);

            _abilityLabel.text = s.AbilityCooldown > 0f
                ? s.Runner.Name + "  " + Mathf.Ceil(s.AbilityCooldown) + "s"
                : s.Runner.Name + "  READY";

            _itemLabel.text = m.HeldItem.HasValue ? "ITEM  " + Elements.ItemName(m.HeldItem.Value) : "NO ITEM";

            if (m.State == GameState.Over && !_resultsBuilt && m.LastResult != null)
            {
                FillResults(m);
                _resultsBuilt = true;
            }
            if (m.State != GameState.Over) _resultsBuilt = false;
        }

        /// While Aj runs, the only thing on screen is the coin counter. The stats, missions, power-up text, combo
        /// text and the item and ability buttons are switched off. Q (item) and E (ability) still work on the keyboard.
        private void ShowOnlyCoinCounter(bool counterShown)
        {
            _stats.gameObject.SetActive(false);
            _combo.gameObject.SetActive(false);
            _missions.gameObject.SetActive(false);
            _powers.gameObject.SetActive(false);
            _abilityLabel.transform.parent.gameObject.SetActive(false);
            _itemLabel.transform.parent.gameObject.SetActive(false);
            _coins.transform.parent.gameObject.SetActive(counterShown);
        }

        private static string GapBars(float gap)
        {
            int bars = Mathf.Clamp(Mathf.CeilToInt(gap / 2f), 0, 5);
            return new string('#', bars) + new string('-', 5 - bars);
        }

        private static string MissionLines(RunSession s)
        {
            var sb = new StringBuilder("MISSIONS\n");
            foreach (MissionDef d in s.Objectives)
            {
                float progress = MissionSystem.ProgressOf(d, s);
                sb.Append(progress >= d.Target ? "[x] " : "[ ] ")
                  .Append(d.Title)
                  .Append("  ")
                  .Append(Mathf.Min(progress, d.Target).ToString("0"))
                  .Append('/')
                  .Append(d.Target.ToString("0"))
                  .Append('\n');
            }
            return sb.ToString();
        }

        /// Fills the run-over panel. Labels and values are two columns with the same line count, so each row lines up.
        private void FillResults(RunManager m)
        {
            RunResult r = m.LastResult;
            _resultLabels.text = "Score\nDistance\nCoins collected\nBest stack\nBest combo\nCoins earned";
            _resultValues.text = r.Score.ToString("N0") + "\n"
                               + r.Distance.ToString("0") + " m\n"
                               + r.RelicsCollected + "\n"
                               + r.MaxStack + "\n"
                               + r.MaxCombo + "\n"
                               + "+" + r.CoinsEarned;

            var titles = new StringBuilder();
            var status = new StringBuilder();
            foreach (MissionResult mr in r.Objectives)
            {
                titles.Append(mr.Def.Title).Append('\n');
                status.Append(mr.Completed ? "<color=#F2C14E>DONE</color>" : "<color=#9AA3B2>OPEN</color>").Append('\n');
            }
            _resultMissionTitles.text = titles.ToString();
            _resultMissionStatus.text = status.ToString();

            // Two lines at most, so the list never reaches the button. Any others are counted in the header.
            int total = m.LastUnlocks.Count;
            int shown = 0;
            var list = new StringBuilder();
            foreach (AchievementDef a in m.LastUnlocks)
            {
                if (shown == 2) break;
                list.Append(a.Title).Append('\n');
                shown++;
            }
            _resultAchHeader.text = total == 0 ? "" : "NEW ACHIEVEMENTS" + (total > shown ? "   +" + (total - shown) + " more" : "");
            _resultAchList.text = list.ToString();
        }

        /// A rounded shape drawn in code, so it exists in every build. The radius is in texels: half the size gives a disc.
        private static Sprite RoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            float half = size / 2f - 0.5f;
            float inner = half - radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x - half) - inner;
                    float py = Mathf.Abs(y - half) - inner;
                    float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude
                                  + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - outside));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                                 SpriteMeshType.FullRect, border);
        }

        /// A coin counter at the top centre: a gold coin and how many coins the run has collected.
        /// The pill is a capsule: its ends are fully rounded.
        private void BuildCoinCounter(Transform canvas)
        {
            if (_pill == null) _pill = RoundedSprite(128, 48);
            if (_disc == null) _disc = RoundedSprite(64, 32);

            RectTransform pill = MakeRect(canvas, TopCentre, TopCentre, new Vector2(0f, -40f), new Vector2(260f, 96f));
            pill.gameObject.name = "Coin Counter";
            Image pillImage = pill.gameObject.AddComponent<Image>();
            pillImage.sprite = _pill;
            pillImage.type = Image.Type.Sliced;
            pillImage.color = new Color(0.05f, 0.05f, 0.1f, 0.85f);

            RectTransform coin = MakeRect(pill, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                                          new Vector2(14f, 0f), new Vector2(68f, 68f));
            coin.gameObject.name = "Coin";
            Image coinImage = coin.gameObject.AddComponent<Image>();
            coinImage.sprite = _disc;
            coinImage.color = new Color(1f, 0.76f, 0.2f);

            RectTransform shine = MakeRect(coin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                           Vector2.zero, new Vector2(44f, 44f));
            shine.gameObject.name = "Coin Shine";
            Image shineImage = shine.gameObject.AddComponent<Image>();
            shineImage.sprite = _disc;
            shineImage.color = new Color(1f, 0.9f, 0.5f);

            _coins = MakeText(pill, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f),
                              new Vector2(170f, 90f), 52, TextAnchor.MiddleRight);
        }

        private void BuildRevivePanel(Transform canvas)
        {
            _revivePanel = BuildPanel(canvas, new Vector2(780f, 500f));
            Transform p = _revivePanel.transform;
            PanelText(p, TopCentre, TopCentre, new Vector2(0f, -56f), new Vector2(740f, 90f), 68,
                      TextAnchor.UpperCenter, Accent).text = "CAUGHT";
            Rule(p, new Vector2(0f, -150f), new Vector2(120f, 4f), Accent);
            PanelText(p, TopCentre, TopCentre, new Vector2(0f, -190f), new Vector2(700f, 160f), 40,
                      TextAnchor.UpperCenter, Paper).text = "The guardian caught you.\nRevive with 5 relics?";

            PanelButton(p, new Vector2(-190f, 50f), new Vector2(330f, 120f), "REVIVE", Accent, Ink,
                        () => { if (Manager != null) Manager.AcceptRevive(); });
            PanelButton(p, new Vector2(190f, 50f), new Vector2(330f, 120f), "END RUN", Edge, Paper,
                        () => { if (Manager != null) Manager.DeclineRevive(); });
            _revivePanel.SetActive(false);
        }

        private void BuildResultsPanel(Transform canvas)
        {
            _resultsPanel = BuildPanel(canvas, new Vector2(880f, 1020f));
            Transform p = _resultsPanel.transform;

            PanelText(p, TopCentre, TopCentre, new Vector2(0f, -44f), new Vector2(840f, 90f), 64,
                      TextAnchor.UpperCenter, Paper).text = "RUN OVER";
            Rule(p, new Vector2(0f, -132f), new Vector2(120f, 4f), Accent);

            _resultLabels = PanelText(p, TopLeft, TopLeft, new Vector2(60f, -162f), new Vector2(400f, 300f), 34,
                                      TextAnchor.UpperLeft, Muted);
            _resultValues = PanelText(p, TopRight, TopRight, new Vector2(-60f, -162f), new Vector2(400f, 300f), 34,
                                      TextAnchor.UpperRight, Paper);
            _resultLabels.lineSpacing = 1.2f;
            _resultValues.lineSpacing = 1.2f;

            Rule(p, new Vector2(0f, -492f), new Vector2(760f, 2f), Edge);

            PanelText(p, TopLeft, TopLeft, new Vector2(60f, -520f), new Vector2(760f, 40f), 24,
                      TextAnchor.UpperLeft, Muted).text = "MISSIONS";
            _resultMissionTitles = PanelText(p, TopLeft, TopLeft, new Vector2(60f, -560f), new Vector2(560f, 200f), 32,
                                             TextAnchor.UpperLeft, Paper);
            _resultMissionStatus = PanelText(p, TopRight, TopRight, new Vector2(-60f, -560f), new Vector2(200f, 200f), 32,
                                             TextAnchor.UpperRight, Paper);
            _resultMissionTitles.lineSpacing = 1.2f;
            _resultMissionStatus.lineSpacing = 1.2f;

            _resultAchHeader = PanelText(p, TopLeft, TopLeft, new Vector2(60f, -730f), new Vector2(760f, 40f), 24,
                                         TextAnchor.UpperLeft, Accent);
            _resultAchList = PanelText(p, TopLeft, TopLeft, new Vector2(60f, -768f), new Vector2(760f, 200f), 32,
                                       TextAnchor.UpperLeft, Accent);
            _resultAchList.lineSpacing = 1.2f;

            PanelButton(p, new Vector2(0f, 40f), new Vector2(760f, 104f), "PLAY AGAIN", Accent, Ink,
                        () => { if (Manager != null) Manager.StartRun(); });
            _resultsPanel.SetActive(false);
        }

        /// A solid rectangle with a thin edge and a gold top bar. Sharp corners, no transparency.
        private GameObject BuildPanel(Transform parent, Vector2 size)
        {
            RectTransform outer = MakeRect(parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                           Vector2.zero, size + Vector2.one * 4f);
            outer.gameObject.name = "Panel";
            outer.gameObject.AddComponent<Image>().color = Edge;

            RectTransform body = MakeRect(outer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            body.gameObject.name = "Panel Body";
            body.gameObject.AddComponent<Image>().color = Ink;

            RectTransform bar = MakeRect(body, TopLeft, TopLeft, Vector2.zero, new Vector2(size.x, 6f));
            bar.gameObject.name = "Accent Bar";
            bar.gameObject.AddComponent<Image>().color = Accent;
            return outer.gameObject;
        }

        /// Text on a solid panel: a plain colour, no outline.
        private Text PanelText(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
                               int fontSize, TextAnchor align, Color colour)
        {
            RectTransform rt = MakeRect(parent, anchor, pivot, pos, size);
            rt.gameObject.name = "Text";
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = _font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = colour;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// A sharp-cornered button. Its label is centred.
        private void PanelButton(Transform parent, Vector2 pos, Vector2 size, string label,
                                 Color fill, Color textColour, System.Action onClick)
        {
            RectTransform rt = MakeRect(parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos, size);
            rt.gameObject.name = label + " Button";

            Image image = rt.gameObject.AddComponent<Image>();
            image.color = fill;

            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());

            Text text = PanelText(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size,
                                  44, TextAnchor.MiddleCenter, textColour);
            text.text = label;
        }

        private void Rule(Transform parent, Vector2 pos, Vector2 size, Color colour)
        {
            RectTransform rt = MakeRect(parent, TopCentre, TopCentre, pos, size);
            rt.gameObject.name = "Rule";
            rt.gameObject.AddComponent<Image>().color = colour;
        }

        private void BuildEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private Transform BuildCanvas()
        {
            var go = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            return go.transform;
        }

        private static RectTransform MakeRect(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Element", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private Text MakeText(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
                              int fontSize, TextAnchor align)
        {
            RectTransform rt = MakeRect(parent, anchor, pivot, pos, size);
            rt.gameObject.name = "Text";
            Text t = rt.gameObject.AddComponent<Text>();
            StyleText(t, fontSize, align);
            return t;
        }

        private void StyleText(Text t, int fontSize, TextAnchor align)
        {
            t.font = _font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = Color.white;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        }

        /// Returns the label so the caller can update it.
        private Text MakeButton(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
                                string label, System.Action onClick)
        {
            RectTransform rt = MakeRect(parent, anchor, pivot, pos, size);
            rt.gameObject.name = label + " Button";

            Image image = rt.gameObject.AddComponent<Image>();
            image.color = new Color(0.08f, 0.08f, 0.08f, 0.7f);

            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());

            RectTransform labelRect = MakeRect(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            labelRect.gameObject.name = label + " Label";
            Text text = labelRect.gameObject.AddComponent<Text>();
            StyleText(text, 40, TextAnchor.MiddleCenter);
            text.text = label;
            return text;
        }
    }
}
