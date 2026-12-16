#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float CannonRecordingFps = 20f;
        private StreamWriter cannonHumanWriter;
        private string cannonHumanFolder;
        private string cannonHumanStatus;
        private string cannonHumanPendingStop;
        private float cannonHumanStartedAt, cannonHumanNextCapture;
        private CannonHumanStep cannonHumanStep;
        private RenderTexture cannonHumanScreen, cannonHumanSmall;
        private Texture2D cannonHumanPixels;

        [Serializable]
        private sealed class CannonHumanStep
        {
            public int frame;
            public float realtime, dt, waveTime, horizontal, hpBefore, hpAfter;
            public bool leftDown, leftHeld, leftUp, sideBack, sideForward, keyReload;
            public bool fireRequested, reloadRequested, fireAccepted, reloadAccepted;
            public Vector2 mouse;
            public List<CannonHumanPointer> pointers = new List<CannonHumanPointer>();
        }

        [Serializable]
        private struct CannonHumanPointer
        {
            public string action;
            public int id;
            public Vector2 point;
        }

        private void StartCannonHumanRecording()
        {
            if (!campaignCannonActive || campaignCannonFinished || state != RunState.Paused ||
                campaignCannonMode != CannonComparisonMode.ManualOptional || elapsed != WaveDuration || cannonHumanWriter != null)
                return;
            try
            {
                string root = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library", "CannonHumanRecordings");
                cannonHumanFolder = Path.Combine(root, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6));
                Directory.CreateDirectory(Path.Combine(cannonHumanFolder, "frames"));
                cannonHumanWriter = new StreamWriter(Path.Combine(cannonHumanFolder, "timeline.jsonl")) { AutoFlush = true };
                cannonHumanStartedAt = Time.realtimeSinceStartup;
                cannonHumanNextCapture = 0f;
                cannonHumanStatus = null;
                WriteCannonHumanLine("{\"kind\":\"header\",\"version\":1,\"stage\":2,\"wave\":2,\"mode\":\"C\",\"seed\":" + campaignCannonSeed + ",\"captureFps\":20}");
                ResumeBattle();
            }
            catch (Exception e)
            {
                FailCannonHumanRecording(e);
            }
        }

        private void WriteCannonHumanLine(string line) => cannonHumanWriter.WriteLine(line);

        private void BeginCannonHumanStep(float dt)
        {
            if (cannonHumanWriter == null)
                return;
            try
            {
                var p = (Vector2)Input.mousePosition;
                cannonHumanStep = new CannonHumanStep
                {
                    frame = Time.frameCount, realtime = Time.realtimeSinceStartup - cannonHumanStartedAt,
                    dt = dt, waveTime = elapsed - WaveDuration, hpBefore = integrity, mouse = CannonHumanPoint(p),
                    leftDown = Input.GetMouseButtonDown(0), leftHeld = Input.GetMouseButton(0), leftUp = Input.GetMouseButtonUp(0),
                    sideBack = Input.GetKeyDown(KeyCode.Mouse3), sideForward = Input.GetKeyDown(KeyCode.Mouse4), keyReload = Input.GetKeyDown(KeyCode.R)
                };
            }
            catch (Exception e) { FailCannonHumanRecording(e); }
        }

        private Vector2 CannonHumanPoint(Vector2 p)
        {
            Rect v = PortraitViewport(Screen.width, Screen.height);
            return new Vector2((p.x - v.xMin) / Mathf.Max(1f, v.width), (Screen.height - p.y - v.yMin) / Mathf.Max(1f, v.height));
        }

        private void RecordCannonHumanPointer(string action, int id, Vector2 position)
        {
            if (cannonHumanStep != null)
                cannonHumanStep.pointers.Add(new CannonHumanPointer { action = action, id = id, point = CannonHumanPoint(position) });
        }

        private void EndCannonHumanStep()
        {
            if (cannonHumanStep == null)
                return;
            try
            {
                CannonHumanStep step = cannonHumanStep;
                cannonHumanStep = null;
                step.hpAfter = integrity;
                WriteCannonHumanLine("{\"kind\":\"input\",\"data\":" + JsonUtility.ToJson(step) + "}");
                if (cannonHumanPendingStop != null)
                {
                    StopCannonHumanRecording(cannonHumanPendingStop);
                    return;
                }
                if (step.realtime >= cannonHumanNextCapture && state == RunState.Fighting)
                {
                    cannonHumanNextCapture = step.realtime + 1f / CannonRecordingFps - .005f;
                    StartCoroutine(CaptureCannonHumanFrame(step, cannonHumanWriter));
                }
            }
            catch (Exception e) { FailCannonHumanRecording(e); }
        }

        private IEnumerator CaptureCannonHumanFrame(CannonHumanStep step, StreamWriter writer)
        {
            yield return new WaitForEndOfFrame();
            if (cannonHumanWriter != writer || state != RunState.Fighting || Time.frameCount != step.frame)
                yield break;
            RenderTexture previous = RenderTexture.active;
            try
            {
                int width = Screen.width, height = Screen.height;
                Rect viewport = PortraitViewport(width, height);
                if (viewport.width < 1 || viewport.height < 1)
                    yield break;
                const int sampleWidth = 270, sampleHeight = 585;
                if (cannonHumanScreen == null || cannonHumanScreen.width != width || cannonHumanScreen.height != height)
                {
                    if (cannonHumanScreen != null) { cannonHumanScreen.Release(); Destroy(cannonHumanScreen); }
                    cannonHumanScreen = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
                }
                if (cannonHumanSmall == null)
                {
                    cannonHumanSmall = new RenderTexture(sampleWidth, sampleHeight, 0, RenderTextureFormat.ARGB32);
                    cannonHumanPixels = new Texture2D(sampleWidth, sampleHeight, TextureFormat.RGB24, false);
                }
                ScreenCapture.CaptureScreenshotIntoRenderTexture(cannonHumanScreen);
                // Screen capture is top-origin on D3D; restore the upright portrait and crop in that origin.
                bool topOrigin = SystemInfo.graphicsUVStartsAtTop;
                Graphics.Blit(cannonHumanScreen, cannonHumanSmall,
                    new Vector2(viewport.width / width, (topOrigin ? -1f : 1f) * viewport.height / height),
                    new Vector2(viewport.xMin / width, topOrigin ? viewport.yMax / height : (height - viewport.yMax) / height));
                RenderTexture.active = cannonHumanSmall;
                cannonHumanPixels.ReadPixels(new Rect(0, 0, sampleWidth, sampleHeight), 0, 0, false);
                string file = $"frames/{step.frame:D07}.jpg";
                File.WriteAllBytes(Path.Combine(cannonHumanFolder, file), cannonHumanPixels.EncodeToJPG(80));
                WriteCannonHumanLine($"{{\"kind\":\"image\",\"frame\":{step.frame},\"file\":\"{file}\"}}");
            }
            catch (Exception e) { FailCannonHumanRecording(e); }
            finally { RenderTexture.active = previous; }
        }

        private void StopCannonHumanRecording(string reason)
        {
            if (cannonHumanWriter == null)
                return;
            if (cannonHumanStep != null && reason != "playmode_exit")
            {
                cannonHumanPendingStop = reason;
                return;
            }
            try
            {
                WriteCannonHumanLine($"{{\"kind\":\"end\",\"reason\":\"{reason}\",\"hp\":{integrity.ToString("R", CultureInfo.InvariantCulture)},\"kills\":{kills}}}");
                cannonHumanStatus = "录制已保存 · " + Path.GetFileName(cannonHumanFolder);
            }
            catch (Exception e) { Debug.LogException(e); cannonHumanStatus = "录制保存失败"; }
            finally { ReleaseCannonHumanRecording(); }
        }

        private void FailCannonHumanRecording(Exception e)
        {
            Debug.LogException(e);
            cannonHumanStatus = "录制失败 · 请查看 Unity Console";
            ReleaseCannonHumanRecording();
        }

        private void ReleaseCannonHumanRecording()
        {
            var writer = cannonHumanWriter;
            cannonHumanWriter = null;
            cannonHumanStep = null;
            cannonHumanPendingStop = null;
            if (writer != null)
            {
                try { writer.Dispose(); }
                catch (IOException e) { Debug.LogException(e); }
            }
            if (cannonHumanScreen != null) { cannonHumanScreen.Release(); Destroy(cannonHumanScreen); cannonHumanScreen = null; }
            if (cannonHumanSmall != null) { cannonHumanSmall.Release(); Destroy(cannonHumanSmall); cannonHumanSmall = null; }
            if (cannonHumanPixels != null) { Destroy(cannonHumanPixels); cannonHumanPixels = null; }
        }
    }
}
#endif
