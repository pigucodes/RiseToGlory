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
        public Career Career { get; private set; }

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

            Db = GameData.Load();
            Sfx.Create(gameObject);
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
            var bg = Ui.Box(canvasRect, Ui.Bg, "Background");
            Ui.Fill(bg.rectTransform);
            var lines = Ui.Box(canvasRect, Color.white, "PitchLines");
            lines.sprite = Art.PitchLines();
            lines.raycastTarget = false;
            Ui.Fill(lines.rectTransform);
            screenRoot = Ui.Fill(Ui.Rect(canvasRect, "Screen"));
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
            screen.Build(screenRoot);
            if (newScreen) Motion.EnterScreen(screenRoot, first);   // a screen rebuilding itself doesn't fade again
        }

        public void ShowMainMenu() => Show(new MainMenuScreen());

        public void ShowTrophies()
        {
            if (Career != null) Show(new TrophyCabinetScreen());
        }

        public void StartCareer(Career career)
        {
            Career = career;
            SaveNow();
            Show(new HubScreen());
        }

        public bool LoadCareer()
        {
            var state = SaveSystem.Load();
            if (state == null) return false;
            Career = new Career(Db, state);
            Show(new HubScreen());
            return true;
        }

        public void SaveNow()
        {
            if (Career != null) SaveSystem.Save(Career.S);
        }

        /// <summary>Call after any change to career state: autosaves and redraws the hub.</summary>
        public void Refresh()
        {
            SaveNow();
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
