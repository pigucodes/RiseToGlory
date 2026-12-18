using RiseToGlory.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RiseToGlory.Game
{
    public abstract class ScreenBase
    {
        protected GameApp App => GameApp.Instance;
        public abstract void Build(RectTransform root);
        /// <summary>Space / Enter. Return true if it did something.</summary>
        public virtual bool OnContinue() => false;
        /// <summary>Number keys 1-9. Return true if it did something.</summary>
        public virtual bool OnNumber(int n) => false;
        /// <summary>Arrow keys, B, A and R as "up", "down", "left", "right", "b", "a" (the Konami code), "r" (career records).</summary>
        public virtual void OnRawKey(string key) { }
        /// <summary>Esc. Return true if it did something.</summary>
        public virtual bool OnBack() => false;
        /// <summary>T. Return true if it did something.</summary>
        public virtual bool OnTrophies() => false;
    }

    /// <summary>
    /// Entry point. Spawns itself after any scene loads, builds the canvas from code and switches screens.
    /// </summary>
    public class GameApp : MonoBehaviour
    {
        public static GameApp Instance { get; private set; }

        public GameDatabase Db { get; private set; }
        GameDatabase modernDb;
        readonly System.Collections.Generic.Dictionary<string, GameDatabase> eraDbs = new System.Collections.Generic.Dictionary<string, GameDatabase>();

        /// <summary>The present-day world for an empty id, otherwise a Classics era's (loaded once). Falls back to today's if missing.</summary>
        public GameDatabase DatabaseFor(string eraId)
        {
            if (string.IsNullOrEmpty(eraId)) return modernDb;
            if (!eraDbs.TryGetValue(eraId, out var db)) eraDbs[eraId] = db = GameData.LoadEra(eraId);
            return db ?? modernDb;
        }

        /// <summary>Switch the world screens read from, and the look and sound with it: "" for today (Floodlit), or a Classics era id.</summary>
        public void UseEra(string eraId)
        {
            UseEraData(eraId);
            UseTheme(Themes.For(eraId));
        }

        /// <summary>Switch only the world screens read from, keeping the current look: for screens that show an era's data
        /// in another theme, such as the era picker on the Classics shelf.</summary>
        public void UseEraData(string eraId) => Db = DatabaseFor(eraId);

        Image background, backdrop, overlay;
        bool fontsReady;

        /// <summary>Draw and sound from now on in <paramref name="t"/> (null: Floodlit): colours, fonts, shapes, the
        /// background behind every screen, the overlay over it, and the sound set. Takes effect on the next screen built.</summary>
        /// <summary>Jolt the TV scanlines for a moment (the Maradona Era's goals); nothing in themes without them.</summary>
        public void Jitter(float seconds)
        {
            if (overlay != null && overlay.enabled) StartCoroutine(JitterRoutine(seconds));
        }

        System.Collections.IEnumerator JitterRoutine(float seconds)
        {
            var rt = overlay.rectTransform;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                rt.anchoredPosition = new Vector2(0, Random.Range(-3, 4));
                yield return null;
            }
            rt.anchoredPosition = Vector2.zero;
        }

        public void UseTheme(ThemeDef t)
        {
            t ??= Themes.Floodlit;
            Ui.UseTheme(t);
            if (fontsReady) Fonts.Use(t);
            Sfx.UseSet(t.soundSet);
            if (background == null) return;   // the canvas isn't built yet; BuildCanvas applies the theme
            background.color = Ui.Bg;
            backdrop.sprite = Art.Background(t);
            backdrop.enabled = backdrop.sprite != null;
            overlay.sprite = Art.Overlay(t);
            overlay.type = Image.Type.Tiled;
            overlay.enabled = overlay.sprite != null;
        }
        public Career Career { get; private set; }
        public ChangelogFile Changelog { get; private set; }

        RectTransform screenRoot;
        ScreenBase current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("RiseToGlory").AddComponent<GameApp>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;

            bool tmpReady;
            try { tmpReady = TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null; } catch { tmpReady = false; }
            if (!tmpReady)
                Debug.LogError("TextMeshPro essentials are missing. Use Window > TextMeshPro > Import TMP Essential Resources, then press Play again.");

            modernDb = Db = GameData.Load();
            Changelog = GameData.LoadChangelog();
            Prefs.Load();
#if !UNITY_EDITOR
            Prefs.ApplyDisplay();
#endif
            Sfx.Create(gameObject);
            Radio.Create(gameObject);
            fontsReady = tmpReady;
            if (tmpReady) Fonts.Load();
            BuildCanvas();
            EnsureEventSystem();
            ShowMainMenu();
        }

        void BuildCanvas()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var canvasRect = (RectTransform)canvasGo.transform;
            background = Ui.Box(canvasRect, Ui.Bg, "Background");
            Ui.Fill(background.rectTransform);
            backdrop = Ui.Box(canvasRect, Color.white, "Backdrop");   // Floodlit: the pitch markings
            backdrop.raycastTarget = false;
            Ui.Fill(backdrop.rectTransform);
            screenRoot = Ui.Fill(Ui.Rect(canvasRect, "Screen"));
            overlay = Ui.Box(canvasRect, Color.white, "Overlay");     // the Maradona Era's scanlines, over every screen
            overlay.raycastTarget = false;
            Ui.Fill(overlay.rectTransform);
            UseTheme(Ui.Theme);
            BuildVersionLabel(canvasRect);
            TooltipLayer.Create(canvasRect);
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            DontDestroyOnLoad(es);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || current == null || TypingInField()) return;
            if (kb.upArrowKey.wasPressedThisFrame) current.OnRawKey("up");
            else if (kb.downArrowKey.wasPressedThisFrame) current.OnRawKey("down");
            else if (kb.leftArrowKey.wasPressedThisFrame) current.OnRawKey("left");
            else if (kb.rightArrowKey.wasPressedThisFrame) current.OnRawKey("right");
            else if (kb.bKey.wasPressedThisFrame) current.OnRawKey("b");
            else if (kb.aKey.wasPressedThisFrame) current.OnRawKey("a");
            else if (kb.rKey.wasPressedThisFrame) current.OnRawKey("r");
            else if (kb.cKey.wasPressedThisFrame) current.OnRawKey("c");
            if (current == null) return;
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                if (current.OnContinue()) Sfx.Play(Sound.Click);
                return;
            }
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (current.OnBack()) Sfx.Play(Sound.Back);
                return;
            }
            if (kb.tKey.wasPressedThisFrame)
            {
                if (current.OnTrophies()) Sfx.Play(Sound.Click);
                return;
            }
            for (int i = 1; i <= 9; i++)
            {
                if (kb[(Key)((int)Key.Digit1 + i - 1)].wasPressedThisFrame || kb[(Key)((int)Key.Numpad1 + i - 1)].wasPressedThisFrame)
                {
                    if (current.OnNumber(i)) Sfx.Play(Sound.Click);
                    return;
                }
            }
        }

        static bool TypingInField()
        {
            var sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return sel != null && sel.TryGetComponent<TMP_InputField>(out var f) && f.isFocused;
        }

        // ------------------------------------------------------------ navigation

        public void Show(ScreenBase screen)
        {
            TooltipLayer.Hide();
            bool newScreen = current == null || current.GetType() != screen.GetType();
            Ui.Clear(screenRoot);
            int first = screenRoot.childCount;   // old children are only destroyed at the end of the frame
            current = screen;
            Radio.Duck(screen is MatchTickerScreen);   // music sits under the match
            screen.Build(screenRoot);
            if (newScreen) Motion.EnterScreen(screenRoot, first);   // a screen rebuilding itself doesn't fade again
        }

        public void ShowMainMenu()
        {
            UseEra("");
            Show(new MainMenuScreen());
        }

        public void ShowTrophies()
        {
            if (Career != null) Show(new TrophyCabinetScreen());
        }

        /// <summary>The save slot of the career being played (0-4 normal, 5-7 secret, 8-10 Classics).</summary>
        public int Slot { get; private set; }

        public void StartCareer(Career career, int slot)
        {
            Career = career;
            Slot = slot;
            SaveNow();
            Show(new HubScreen());
        }

        public bool LoadCareer(int slot)
        {
            var state = SaveSystem.Load(slot);
            if (state == null) return false;
            UseEra(state.eraId);
            Career = new Career(Db, state);
            Slot = slot;
            Show(new HubScreen());
            return true;
        }

        /// <summary>Save if autosave is on (it is by default).</summary>
        public void AutoSave()
        {
            if (Prefs.Current.autosave) SaveNow();
        }

        public void ShowSettings(System.Action back) => Show(new SettingsScreen(back));

        /// <summary>The changelog, returning to whatever screen was open.</summary>
        public void ShowChangelog()
        {
            if (current is ChangelogScreen || current is MatchTickerScreen) return;
            var back = current;
            Show(new ChangelogScreen(() => { if (back != null) Show(back); else ShowMainMenu(); }));
        }

        /// <summary>"v0.5.0 · Pre-alpha testing" in the bottom-left corner of every screen; click it for the changelog.</summary>
        void BuildVersionLabel(RectTransform canvasRect)
        {
            var label = Ui.Label(canvasRect, RiseToGlory.Core.Changelog.Label(Changelog), 15, Ui.Muted);
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            label.alpha = 0.75f;
            var r = label.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = Vector2.zero;
            r.anchoredPosition = new Vector2(14, 8);
            r.sizeDelta = new Vector2(320, 24);
            label.raycastTarget = true;
            var btn = label.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(ShowChangelog);
            label.gameObject.AddComponent<Tooltip>().text = "What's new: open the changelog";
        }

        public void SaveNow()
        {
            if (Career != null) SaveSystem.Save(Career.S, Slot);
        }

        /// <summary>Call after any change to career state: autosaves and redraws the hub.</summary>
        public void Refresh()
        {
            AutoSave();
            Show(new HubScreen());
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
