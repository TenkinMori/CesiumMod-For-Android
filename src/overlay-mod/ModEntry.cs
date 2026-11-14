using System;
using System.Collections.Generic;
using System.IO;
using CesiumLoader.SDK.Mods;
using CesiumAndroid;
using CesiumOverlayMod;
using UnityEngine;

public static class ModEntry
{
    public static void Main()
    {
        OverlayController.DebugFile("Main");
        try
        {
            ModBase.Run(new OverlayController());
            OverlayController.DebugFile("Run returned");
        }
        catch (Exception e)
        {
            OverlayController.DebugFile("Run failed: " + e);
        }
    }
}

public sealed class OverlayController : ModBase
{
    public static bool Open;
    public static Rect WindowRect = new Rect(120, 220, 320, 420);
    public static Texture2D Icon;

    public override string Name { get { return "Cesium Overlay"; } }
    public override string Version { get { return "0.2.0"; } }

    public override void OnInitialize()
    {
        DebugFile("OnInitialize");
        LoadIcon();
        try
        {
            GameObject go = new GameObject("CesiumOverlay");
            UnityEngine.Object.DontDestroyOnLoad(go);
            Component c = go.AddComponent(typeof(OverlayBehaviour));
            DebugFile("AddComponent: " + (c != null ? c.GetType().FullName : "null"));
        }
        catch (Exception e)
        {
            DebugFile("AddComponent failed: " + e);
        }
    }

    public static void DebugFile(string message)
    {
        try
        {
            File.AppendAllText("/sdcard/CesiumLoader/overlay_debug.txt",
                DateTime.UtcNow.ToString("o") + " " + message + "\n");
        }
        catch { }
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
                DebugFile("icon decode failed");
                return;
            }
            for (int y = 0; y < h / 2; y++)
            {
                int a = y * w * 4;
                int b = (h - 1 - y) * w * 4;
                for (int i = 0; i < w * 4; i++)
                {
                    byte t = rgba[a + i];
                    rgba[a + i] = rgba[b + i];
                    rgba[b + i] = t;
                }
            }
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgba);
            tex.Apply(false, false);
            Icon = tex;
            OverlayBehaviour.Icon = tex;
            DebugFile("icon loaded " + w + "x" + h);
        }
        catch (Exception e)
        {
            DebugFile("icon failed: " + e.Message);
        }
    }
}

public sealed class OverlayBehaviour : MonoBehaviour
{
    public static Texture2D Icon;
    private static Vector2 _buttonPos = new Vector2(200, 700);
    private static bool _dragging;
    private static bool _moved;
    private static Vector2 _downPos;
    private static Vector2 _dragStartPos;
    private static bool _guiLogged;

    private void OnGUI()
    {
        if (!_guiLogged) { _guiLogged = true; OverlayController.DebugFile("OnGUI"); }

        Rect button = new Rect(_buttonPos.x, _buttonPos.y, 160, 160);

        if (Event.current.type == EventType.MouseDown && button.Contains(Event.current.mousePosition))
        {
            _dragging = true;
            _moved = false;
            _downPos = Event.current.mousePosition;
            _dragStartPos = _buttonPos;
        }

        if (_dragging)
        {
            if (Event.current.type == EventType.MouseDrag)
            {
                _buttonPos = _dragStartPos + (Event.current.mousePosition - _downPos);
                if ((Event.current.mousePosition - _downPos).sqrMagnitude > 36f) _moved = true;
                Event.current.Use();
            }
            else if (Event.current.type == EventType.MouseUp)
            {
                _dragging = false;
                if (!_moved) OverlayController.Open = !OverlayController.Open;
                Event.current.Use();
            }
        }

        if (Icon != null) GUI.DrawTexture(button, Icon);
        else GUI.Box(button, "Mods");

        if (!OverlayController.Open) return;

        OverlayController.WindowRect = GUI.Window(0x0CE51, OverlayController.WindowRect, DrawWindow, "Cesium Mods");
    }

    private static void DrawWindow(int id)
    {
        GUILayout.BeginVertical();
        if (GUILayout.Button("Close")) OverlayController.Open = false;

        List<ActionItem> items = AndroidApi.Actions;
        for (int i = 0; i < items.Count; i++)
        {
            ActionItem item = items[i];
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



