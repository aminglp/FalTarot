using UnityEngine;
using Tarot.Core;
using Tarot.LocalAI;

namespace Tarot.Game
{
    // Composition and lifecycle only. Each table owns its own dependencies.
    public sealed class GameRoot : MonoBehaviour
    {
        [SerializeField]
        TarotSettings settings;
        [SerializeField]
        Camera sceneCamera;
        [SerializeField]
        Transform tableRoot;
        [SerializeField]
        Canvas canvas;
        [SerializeField]
        AudioSource audioSource;
        CryptoIndex random;
        MotionPlayer player;
        TableDirector table;
        GameView view;
        SceneCurtain curtain;
        Phase presented;
        bool staging, stagedShuffle;
        ReadingFlow flow;
        int w, h;
        const string LanguageKey = "Tarot.Locale";
        public void Configure(TarotSettings config, Camera cam, Transform root, Canvas ui, AudioSource source)
        {
            settings = config;
            sceneCamera = cam;
            tableRoot = root;
            canvas = ui;
            audioSource = source;
        }
        void Start()
        {
            Application.targetFrameRate = settings.rules.targetFrameRate;
            random = new CryptoIndex();
            var data = settings.CreateCatalog();
            var rules = settings.rules;
#if TAROT_QA
            var folder = PlayerCheck.Folder;
            bool persian = false;
            System.Action<bool> remember = fa =>
                {};
#else
            var folder = Application.persistentDataPath;
            bool persian = PlayerPrefs.GetInt(LanguageKey, rules.persianByDefault ? 1 : 0) == 1;
            System.Action<bool> remember = fa =>
            {
                PlayerPrefs.SetInt(LanguageKey, fa ? 1 : 0);
                PlayerPrefs.Save();
            };
#endif
            var language = new Language(settings.language.texts, persian);
            var reading = new ReadingSession(data, random, rules.packets, rules.majorSuit);
            var interpreter = new ReadingInterpreter(data, new IntentModel(settings.language.texts));
            var journal = new Journal(folder, rules.maxJournalEntries, data);
            player = new MotionPlayer(settings.motion);
            table = new TableDirector(tableRoot, sceneCamera, settings, player);
            flow = new ReadingFlow(data, reading, language, settings, journal, interpreter,
                                   new TableSound(audioSource, settings.audio), remember,
                                   new LocalReader(data, settings.language.texts, settings.synthesis));
            flow.Changed += Render;
            view = new GameView(canvas, flow, settings, player);
            curtain = new SceneCurtain(canvas, settings.motion, player);
            Render(false, false);
#if TAROT_QA
            if (TableFilm.Enabled) StartCoroutine(new TableFilm().Run(flow, canvas, sceneCamera, player));
            else StartCoroutine(new PlayerCheck().Run(flow, canvas, sceneCamera, player));
#endif
        }
        void Render(bool instant, bool shuffle)
        {
            var phase = flow.Session.Phase;
            if (!instant && !settings.motion.reduceMotion &&
                ((presented == Phase.Home && phase == Phase.Cut) ||
                 (presented == Phase.Cut && phase == Phase.Pick)))
            {
                stagedShuffle = shuffle;
                staging = true;
                view.SuspendInput();
                curtain.Close();
                return;
            }
            Present(instant, shuffle);
        }
        void Present(bool instant, bool shuffle)
        {
            bool entering = !instant && presented != flow.Session.Phase &&
                (flow.Session.Phase == Phase.Cut || flow.Session.Phase == Phase.Pick);
            presented = flow.Session.Phase;
            w = Screen.width;
            h = Screen.height;
            table.Present(flow.Session, Press, instant, shuffle);
            view.Draw(table.Slots, entering);
            curtain.Block(player.Busy);
        }
        void Press(int index)
        {
            if (!player.Busy) flow.Press(index);
        }
        void Update()
        {
            if (flow == null) return;
            player.Tick(Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Time.unscaledDeltaTime);
            if (curtain.Covered)
            {
                staging = false;
                Present(false, stagedShuffle);
                curtain.Open();
            }
            curtain.Block(player.Busy);
            if (staging || player.Busy) return;
            flow.Poll();
            if (w != Screen.width || h != Screen.height) Render(true, false);
            if (Input.GetKeyDown(KeyCode.Escape)) flow.Back();
            if (flow.Current == Page.Table && flow.Session.Phase == Phase.Home)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) flow.Cycle(-1);
                if (Input.GetKeyDown(KeyCode.RightArrow)) flow.Cycle(1);
            }
        }
        void OnDestroy()
        {
            if (flow != null) { flow.Changed -= Render; flow.Cancel(); }
            table?.Dispose();
            random?.Dispose();
        }
    }
}
