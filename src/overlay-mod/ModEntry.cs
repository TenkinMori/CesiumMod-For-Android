using System;
using CesiumOverlayMod;
using System.IO;
using CesiumLoader.SDK.Mods;
using CesiumOverlay;
using UnityEngine;

public static class ModEntry
{
    public static void Main() { ModBase.Run(new OverlayController(), tag: "Overlay"); }
}

public sealed class OverlayController : ModBase
{
    public static bool Open;
    public static Rect WindowRect = new Rect(24, 140, 260, 360);

    public override string Name { get { return "Cesium Overlay"; } }
    public override string Version { get { return "0.1.0"; } }

    public static Texture2D Icon;

    public override void OnInitialize()
    {
        LoadIcon();
        try
        {
            GameObject go = new GameObject("CesiumOverlay");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent(typeof(OverlayBehaviour));
            Log.Info("overlay behaviour added");
        }
        catch (Exception e)
        {
            Log.Warn("overlay add failed: " + e);
        }
    }

    private void LoadIcon()
    {
        try
        {
            byte[] data = File.ReadAllBytes("/sdcard/CesiumLoader/overlay.png");
            int w, h;
            byte[] rgba;
            if (!PngDecoder.TryDecode(data, out w, out h, out rgba))
            {
                Log.Warn("overlay icon decode failed");
                return;
            }
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgba);
            tex.Apply(false, false);
            Icon = tex;
            OverlayBehaviour.Icon = tex;
            Log.Info("overlay icon loaded " + w + "x" + h);
        }
        catch (Exception e)
        {
            Log.Warn("overlay icon load failed: " + e.Message);
        }
    }
}

public sealed class OverlayBehaviour : MonoBehaviour
{
    public static Texture2D Icon;

    private void OnGUI()
    {
        if (!OverlayController.Open)
        {
            if (Icon != null)
            {
                if (GUI.Button(new Rect(24, 88, 64, 64), Icon)) OverlayController.Open = true;
            }
            else if (GUI.Button(new Rect(24, 88, 72, 40), "Mods")) OverlayController.Open = true;
            return;
        }

        OverlayController.WindowRect = GUI.Window(0x0CE51, OverlayController.WindowRect, DrawWindow, "Cesium Mods");
    }

    private static void DrawWindow(int id)
    {
        GUILayout.BeginVertical();
        if (GUILayout.Button("Close")) OverlayController.Open = false;

        var items = OverlayApi.Items;
        for (int i = 0; i < items.Count; i++)
        {
            OverlayItem item = items[i];
            if (item.IsToggle)
            {
                bool value = item.Get();
                bool next = GUILayout.Toggle(value, " " + item.Label);
                if (next != value) item.Set(next);
            }
            else if (GUILayout.Button(item.Label))
            {
                if (item.Run != null) item.Run();
            }
        }

        GUILayout.EndVertical();
        GUI.DragWindow(new Rect(0, 0, 1000, 24));
    }
}

