#if TAROT_QA
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Tarot.Core;
using UnityEngine.EventSystems;

namespace Tarot.Game
{
    // Only the validation build compiles this driver. Never read or change player preferences.
    internal sealed class PlayerCheck
    {
        public static string Folder = Path.GetFullPath(
            Path.Combine(Application.dataPath, "../../Session-" + System.Guid.NewGuid().ToString("N")));
        Canvas canvas;
        Camera camera;
        static void Check(bool ok, string message)
        {
            if (!ok)
            {
                Debug.LogError("QA_FAILURE " + message);
                Application.Quit(2);
                throw new System.Exception(message);
            }
        }
        void Click(string id)
        {
            var button = canvas.GetComponentsInChildren<Button>().LastOrDefault(b => b.name == id);
            Check(button != null, "Missing " + id);
            button.onClick.Invoke();
        }
        Vector2[] CheckTable(ReadingFlow flow, int expected)
        {
            Physics.SyncTransforms();
            var cards = flow.Session.Remaining;
            Check(cards.Count == expected, "Wrong deck size");
            var points = new Vector2[expected];
            var hits = new System.Collections.Generic.List<RaycastResult>();
            for (int i = 0; i < expected; i++)
            {
                string key = "Card " + cards[i].id;
                var go = GameObject.Find(key);
                Check(go != null, "Missing " + key);
                var view = go.GetComponent<CardView>();
                var box = go.GetComponentInChildren<BoxCollider>();
                Check(view.Index == i && box.enabled, "Index " + key);
                var point = camera.WorldToScreenPoint(box.transform.position);
                points[i] = point;
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                    {
                        var corner = camera.WorldToViewportPoint(box.transform.TransformPoint(
                            new Vector3(x * box.size.x / 2, y * box.size.y / 2, 0)));
                        Check(corner.x > 0 && corner.x < 1 && corner.y > 0 && corner.y < 1,
                              "Off screen " + key);
                    }
                hits.Clear();
                var pointer = new PointerEventData(EventSystem.current) { position = point };
                EventSystem.current.RaycastAll(pointer, hits);
                Check(hits.Count != 0 && hits[0].gameObject.GetComponentInParent<CardView>() == view,
                      "Target blocked " + key);
            }
            Debug.Log("QA_DRAW_HITS " + expected);
            return points;
        }

        void Card(string name)
        {
            var go = GameObject.Find(name);
            Check(go, "Missing " + name);
            var col = go.GetComponentInChildren<BoxCollider>();
            var center = camera.WorldToScreenPoint(col.transform.position);
            var pointer = new PointerEventData(EventSystem.current) { position = center };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<CardView>() != null,
                  "Hit test " + name);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }
        IEnumerator Shot(string name, float before = .42f, float after = .28f)
        {
            yield return new WaitForSecondsRealtime(before);
            string file = Path.Combine(Folder, name + ".png");
            var buffer =
                RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            var prior = RenderTexture.active;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + .5f;
            camera.targetTexture = buffer;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = buffer;
            var frame = new Texture2D(buffer.width, buffer.height, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, buffer.width, buffer.height), 0, 0);
            frame.Apply();
            File.WriteAllBytes(file, frame.EncodeToPNG());
            Object.Destroy(frame);
            camera.targetTexture = null;
            RenderTexture.active = prior;
            RenderTexture.ReleaseTemporary(buffer);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            yield return new WaitForSecondsRealtime(after);
            Debug.Log("QA_SHOT " + file);
        }
        IEnumerator Analyze(ReadingFlow f, string name)
        {
            float start = Time.realtimeSinceStartup;
            while (f.Pending && Time.realtimeSinceStartup - start < 165) yield return null;
            Check(f.Synthesized && !f.Pending, "Missing local AI in " + name);
            Debug.Log("QA_AI " + name + " " + (Time.realtimeSinceStartup - start) + " seconds");
            File.WriteAllText(Path.Combine(Folder,name+".txt"), f.Report.ToText());
            yield return Shot(name);
        }
        public IEnumerator Run(ReadingFlow f, Canvas ui, Camera cam, MotionPlayer player)
        {
            canvas = ui;
            camera = cam;
            Directory.CreateDirectory(Folder);
            Debug.Log("QA_DIR " + Folder);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("Home");
            yield return Shot("Idle");
            Click("Language");
            yield return Shot("Farsi");
            Click("Start");
            yield return null;
            var input = GameObject.Find("Question").GetComponent<TMP_InputField>();
            input.text = "آیا تغییر شغل برای من مناسب است؟";
            yield return Shot("Intention");
            Click("Begin");
            Check(player.Busy, "No transition to cut");
            var begin = canvas.GetComponentsInChildren<Button>().Single(b => b.name == "Begin");
            Check(!begin.IsInteractable(), "Keyboard submit enabled while staging");
            begin.OnSubmit(new BaseEventData(EventSystem.current));
            Check(f.Session.Phase == Phase.Cut, "Duplicate submit");
            yield return Shot("Fade", .44f, .01f);
            yield return Shot("Deal", .71f, .01f);
            yield return new WaitUntil(() => !player.Busy);
            yield return Shot("Cut");
            Card("Packet 1-1-3");
            Check(player.Busy, "No transition to board");
            yield return Shot("SpreadOut", 1.53f, .01f);
            yield return new WaitUntil(() => !player.Busy);
            Check(f.Session.Phase == Phase.Pick, "Cut phase");
            var seats = CheckTable(f, 78);
            yield return Shot("Draw");
            var first = f.Session.Remaining[39];
            var last = f.Session.Remaining[77];
            var next = f.Session.Remaining[40];
            Card("Card " + first.id);
            yield return new WaitUntil(() => !player.Busy);
            Check(f.Session.Drawn.Count == 1 && f.Session.Drawn[0].Equals(first), "First draw");
            var kept = CheckTable(f, 77);
            Check(f.Session.Remaining[39].Equals(next) &&
                  kept.Select((v,i) => Vector2.Distance(v, seats[i])).Max() < .5f, "Gap not closed");
            yield return Shot("AfterPick");
            Card("Card " + last.id);
            yield return new WaitUntil(() => !player.Busy);
            Check(f.Session.Drawn[1].Equals(last), "Last card mismatch");
            CheckTable(f, 76);
            Click("Draw");
            yield return new WaitUntil(() => !player.Busy);
            Card("Card " + f.Session.Drawn[0].id);
            yield return new WaitUntil(() => !player.Busy);
            Click("FlipAll");
            yield return new WaitUntil(() => !player.Busy);
            yield return Shot("Revealed");
            Click("Result");
            yield return Shot("Pending");
            yield return Analyze(f, "Interpretation");
            Check(!string.IsNullOrEmpty(f.Report.Context), "Local intent");
            Click("ShowDetails");
            Check(f.ShowDetails, "Details expanded");
            yield return Shot("Details");
            Click("Save");
            Check(f.Journal.Items.Count == 1, "Save");
            Click("Export");
            Click("Reset");
            Click("History");
            Click("OpenSaved");
            Check(f.Report.Rows.Count == 3, "Reload");
            Check(f.Synthesized && !f.Pending, "Missing saved synthesis");
            Click("Locale");
            Check(f.Pending, "Expected English re-read");
            Click("Quick");
            Check(!f.Pending && !f.Synthesized, "Cancel pending");
            yield return Shot("English");
            Click("Reset");
            Click("Library");
            yield return Shot("Library");
            Click("Back");
            Click("Spreads");
            Click("Select-celtic");
            Click("Start");
            Click("Major");
            Click("Begin");
            yield return new WaitUntil(() => !player.Busy);
            Card("Packet 2-1-3");
            yield return new WaitUntil(() => !player.Busy);
            CheckTable(f, 22);
            yield return Shot("MajorDraw");
            Card("Card " + f.Session.Remaining[0].id);
            yield return new WaitUntil(() => !player.Busy);
            CheckTable(f, 21);
            Click("Draw");
            yield return new WaitUntil(() => !player.Busy);
            Click("FlipAll");
            yield return new WaitUntil(() => !player.Busy);
            yield return Shot("Celtic");
            Click("Result");
            Check(f.Report.Rows.Count == 10 && f.Report.Context == "", "No intention");
            yield return Analyze(f, "NoIntentEnglish");
            Click("Locale");
            f.Reset();
            Check(!f.Pending, "Stale request");
            f.Select("single");
            f.Begin();
            yield return new WaitUntil(() => !player.Busy);
            f.Press(0);
            yield return new WaitUntil(() => !player.Busy);
            f.Press(1);
            yield return new WaitUntil(() => !player.Busy);
            f.Reveal(true);
            yield return new WaitUntil(() => !player.Busy);
            yield return Shot("Single");
            yield return Shot("Flame");
            if (Screen.width >= Screen.height)
            {
                string question = "برای کار با دوستم شریک بشم یا پروژه رو تنهایی شروع کنم؟";
                var moon = new Pick(18,false);
                var sun = new Pick(19,false);
                var strength = new Pick(8,false);
                f.Read(new Reading { spread = "time",
                    question = "بهتره برای نمایشگاه با دوستم غرفه بگیرم یا تنهایی شروع کنم؟",
                    picks = new[] { moon, strength, sun } });
                yield return Analyze(f, "Exhibition");
                f.Read(new Reading { spread = "time", question = question,
                    picks = new[] { moon, strength, sun } });
                yield return Analyze(f, "FirstOrder");
                var answer = f.Report.Answer;
                f.Read(new Reading { spread = "time", question = question,
                    picks = new[] { sun, strength, moon } });
                yield return Analyze(f, "SecondOrder");
                Check(answer != f.Report.Answer, "Identical synthesis after position swap");
                var second = f.Report.Answer;
                f.Read(new Reading { spread = "time", question = "",
                    picks = new[] { sun, strength, moon } });
                yield return Analyze(f, "NoIntent");
                Check(f.Report.Answer != second, "Missing change of intention");
                f.Read(new Reading { spread = "single", question = "چطور تمرین طراحی را شروع کنم؟",
                    picks = new[] { new Pick(18,true) } });
                yield return Analyze(f, "SingleReversed");
                f.Read(new Reading { spread = "year", question = "",
                    picks = Enumerable.Range(0,12).Select(i => new Pick(i,i%2 == 0)).ToArray() });
                yield return Analyze(f, "Year");
            }
            Debug.Log("QA_SUCCESS");
            Application.Quit(0);
        }
    }
}
#endif
