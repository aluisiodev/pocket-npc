using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// <summary>In a build started with -gif folder: types a short talk with the innkeeper and saves each frame.</summary>
public sealed class GifTake : MonoBehaviour
{
    static readonly string[] Said = { "got any rooms left?", "yes", "i heard theres a dragon up there", "how do i kill it" };
    string folder;
    int frame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        var args = System.Environment.GetCommandLineArgs();
        int at = System.Array.IndexOf(args, "-gif");
        if (at < 0 || Application.isEditor) return;
        var take = new GameObject("GifTake").AddComponent<GifTake>();
        take.folder = args[at + 1];
        Directory.CreateDirectory(take.folder);
    }

    IEnumerator Start()
    {
        Application.runInBackground = true;
        Time.captureFramerate = 12;
        yield return null; yield return null;
        var input = (InputField)FindObjectOfType(typeof(InputField));
        yield return Shoot(10);
        foreach (string message in Said)
        {
            for (int i = 1; i <= message.Length; i++) { input.text = message.Substring(0, i); yield return Shoot(1); }
            yield return Shoot(4);
            input.onEndEdit.Invoke(message);
            yield return Shoot(26);
        }
        yield return Shoot(14);
        Application.Quit();
    }

    IEnumerator Shoot(int times)
    {
        for (int i = 0; i < times; i++)
        {
            yield return new WaitForEndOfFrame();
            var picture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, (frame++).ToString("D4") + ".png"), picture.EncodeToPNG());
            Destroy(picture);
        }
    }
}
