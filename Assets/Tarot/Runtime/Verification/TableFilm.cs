#if TAROT_QA
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Tarot.Game
{
    // Bounded, synthetic screen capture for validation builds only.
    internal sealed class TableFilm
    {
        const int Fps = 30;
        public static bool Enabled => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tableFilm") >= 0;
        public IEnumerator Run(ReadingFlow flow, Canvas canvas, Camera camera, MotionPlayer motion)
        {
            string folder = PlayerCheck.Folder;
            Directory.CreateDirectory(folder);
            Debug.Log("QA_DIR " + folder);
            string tools = Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Tools/Recorder"));
            string encoder = Directory.GetFiles(tools,"ffmpeg*.exe",SearchOption.AllDirectories).Single();
            var buffer = RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
            var frame = new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
            var start = new ProcessStartInfo {
                FileName = encoder, WorkingDirectory = folder, UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true, RedirectStandardInput = true,
                Arguments = $"-v error -f rawvideo -pix_fmt rgb24 -s {buffer.width}x{buffer.height} -r {Fps} " +
                    "-i pipe:0 -vf vflip -an -c:v libx264 -preset veryfast -crf 16 -pix_fmt yuv420p -movflags +faststart -n Tarot.mp4"
            };
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + .5f;
            camera.targetTexture = buffer;
            flow.ChangeLanguage();
            Time.captureFramerate = Fps;
            using (var process = Process.Start(start))
            {
                for (int i = 0; i < Fps*18; i++)
                {
                    if (i == 94)
                    {
                        flow.Open(Page.Intent);
                        flow.Begin();
                        var submit = canvas.GetComponentsInChildren<UnityEngine.UI.Button>()
                            .Single(b => b.name == "Begin");
                        if (submit.IsInteractable()) throw new System.InvalidOperationException("Submit active");
                        submit.OnSubmit(new UnityEngine.EventSystems.BaseEventData(
                            UnityEngine.EventSystems.EventSystem.current));
                        Debug.Log("QA_SUBMIT_BLOCKED");
                    }
                    if (i == 231) flow.Press(1);
                    if (i == 349) flow.Press(37);
                    if (i == 390) flow.Press(13);
                    if (i == 430) flow.Press(56);
                    if (i == 462) flow.Reveal(true);
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    var prior = RenderTexture.active;
                    camera.Render();
                    RenderTexture.active = buffer;
                    frame.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0);
                    frame.Apply();
                    RenderTexture.active = prior;
                    var bytes = frame.GetRawTextureData();
                    process.StandardInput.BaseStream.Write(bytes,0,bytes.Length);
                }
                process.StandardInput.Close();
                if (process.WaitForExit(30000) && process.ExitCode == 0 && !motion.Busy)
                    Debug.Log("QA_FILM_OK");
                else Debug.LogError("QA_FAILURE Film");
            }
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(buffer);
            Object.Destroy(frame);
            Application.Quit();
        }
    }
}
#endif
