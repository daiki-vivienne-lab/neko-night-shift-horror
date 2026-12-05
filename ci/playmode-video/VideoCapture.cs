#if NEKO_TEST_VIDEO
using System;
using System.Collections;
using System.IO;
using System.IO.Compression;
using NUnit.Framework.Interfaces;
using UnityEngine;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(VideoResults))]

public sealed class VideoResults : ITestRunCallback
{
    public void RunStarted(ITest tests) { }
    public void TestStarted(ITest test) { }

    public void TestFinished(ITestResult result)
    {
        if (!result.Test.IsSuite)
            VideoCapture.Finish(result.ResultState.Status == TestStatus.Passed);
    }

    public void RunFinished(ITestResult result)
    {
        VideoCapture.EndRun(result.FailCount == 0 ? 0 : 1);
    }
}

// Runs only in the graphical standalone test player. Read the final backbuffer
// after cameras and IMGUI, including frames spent waiting for scene loads.
public sealed class VideoCapture : MonoBehaviour
{
    private static VideoCapture current;
    private static int? exitCode;
    private bool finished;
    private bool passed;
    private string captureError;
    private Texture2D pixels;
    private string directory;
    private int frames;
    private int lastFrame = -1;
    private const int Fps = 15;
    private const int Limit = 60 * Fps;

    public static IEnumerator Begin(string test)
    {
        while (current != null)
            yield return null;
        if (Screen.width != 1280 || Screen.height != 720)
            throw new InvalidOperationException($"Expected 1280x720, got {Screen.width}x{Screen.height}");
        var path = Path.Combine(Environment.GetEnvironmentVariable("NEKO_VIDEO_FRAMES"), test);
        if (Directory.Exists(path))
            throw new IOException("Recording directory already exists: " + path);
        Directory.CreateDirectory(path);
        var owner = new GameObject("PlayMode video capture");
        DontDestroyOnLoad(owner);
        current = owner.AddComponent<VideoCapture>();
        current.directory = path;
        current.pixels = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
        Time.captureFramerate = Fps;
        current.StartCoroutine(current.Record());
        while (current.frames == 0 && current.captureError == null)
            yield return null;
        if (current.captureError != null)
            throw new IOException(current.captureError);
    }

    private IEnumerator Record()
    {
        var endOfFrame = new WaitForEndOfFrame();
        while (true)
        {
            yield return endOfFrame;
            if (captureError == null)
            {
                try
                {
                    SaveFrame();
                }
                catch (Exception error)
                {
                    captureError = error.Message;
                    Debug.LogWarning("Video capture stopped: " + captureError);
                }
            }
            if (finished)
                break;
        }

        File.WriteAllText(Path.Combine(directory, "result"), captureError ?? (passed ? "passed" : "failed"));
        Destroy(pixels);
        Destroy(gameObject);
        current = null;
        Time.captureFramerate = 0;
        if (exitCode.HasValue)
            Application.Quit(exitCode.Value);
    }

    private void SaveFrame()
    {
        if (frames == Limit)
            throw new IOException("60-second recording limit reached");
        if (lastFrame >= 0 && Time.frameCount != lastFrame + 1)
            throw new IOException("Missed a rendered frame");
        lastFrame = Time.frameCount;
        pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0, false);
        byte[] rgba = pixels.GetRawTextureData();
        using (var file = File.Create(Path.Combine(directory, $"{frames:D4}.rgba.gz")))
        using (var compressed = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            compressed.Write(rgba, 0, rgba.Length);
        frames++;
    }

    public static void MarkPreview()
    {
        File.WriteAllText(Path.Combine(current.directory, "preview"), (current.frames - 1).ToString());
    }

    public static void Finish(bool passed)
    {
        if (current == null)
            return;
        current.passed = passed;
        current.finished = true;
    }

    public static void EndRun(int code)
    {
        if (current == null)
            Application.Quit(code);
        else
            exitCode = code; // Let the final test's last rendered frame reach disk.
    }
}
#endif
