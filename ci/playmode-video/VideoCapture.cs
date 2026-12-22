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
    private int excerptStart = -1;
    private string excerptView;
    private Camera reviewCamera;
    private RenderTexture reviewTarget;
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
        ReleaseReviewCamera();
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
        RenderTexture previousTarget = RenderTexture.active;
        try
        {
            if (reviewCamera != null)
            {
                reviewCamera.Render();
                RenderTexture.active = reviewTarget;
            }

            pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0, false);
        }
        finally
        {
            RenderTexture.active = previousTarget;
        }
        byte[] rgba = pixels.GetRawTextureData();
        using (var file = File.Create(Path.Combine(directory, $"{frames:D4}.rgba.gz")))
        using (var compressed = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            compressed.Write(rgba, 0, rgba.Length);
        frames++;
    }

    public static void BeginFootprintExcerpt(Camera player, bool overhead)
    {
        current.excerptStart = current.frames;
        current.excerptView = overhead ? "overhead" : "player";
        if (!overhead)
            return;

        var owner = new GameObject("Footprint review camera");
        owner.transform.SetParent(current.transform);
        owner.transform.SetPositionAndRotation(new Vector3(-0.10f, 2.65f, -2.10f), Quaternion.Euler(90f, 0f, 0f));

        var view = owner.AddComponent<Camera>();
        view.CopyFrom(player);
        view.enabled = false;
        view.rect = new Rect(0f, 0f, 1f, 1f);
        view.orthographic = true;
        view.orthographicSize = 2.48f;
        view.nearClipPlane = 0.05f;
        current.reviewTarget = new RenderTexture(1280, 720, 24);
        view.targetTexture = current.reviewTarget;
        current.reviewCamera = view;
    }

    public static void EndFootprintExcerpt()
    {
        File.WriteAllText(Path.Combine(current.directory, "footprint-excerpt"),
            $"{current.excerptView} {current.excerptStart} {current.frames}");
        current.ReleaseReviewCamera();
    }

    private void ReleaseReviewCamera()
    {
        if (reviewCamera == null)
            return;

        reviewCamera.targetTexture = null;
        Destroy(reviewCamera.gameObject);
        reviewCamera = null;
        reviewTarget.Release();
        Destroy(reviewTarget);
        reviewTarget = null;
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
