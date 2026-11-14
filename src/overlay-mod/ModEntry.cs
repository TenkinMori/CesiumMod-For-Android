using System;
using System.Collections.Generic;
using System.IO;
using CesiumAndroid;
using CesiumLoader.SDK.Mods;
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
    public static Rect WindowRect = new Rect(120, 200, 560, 440);
    public static Texture2D Icon;
    public static string SelectedMod;

    public override string Name { get { return "Cesium Overlay"; } }
    public override string Version { get { return "0.3.0"; } }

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
    private static bool _styled;

    private void OnGUI()
    {
        if (!_guiLogged) { _guiLogged = true; OverlayController.DebugFile("OnGUI"); }
        if (!_styled)
        {
            _styled = true;
            float sw = Screen.width, sh = Screen.height;
            OverlayController.WindowRect = new Rect(sw * 0.06f, sh * 0.10f, sw * 0.88f, sh * 0.80f);
            GUI.skin.label.fontSize = 28;
            GUI.skin.button.fontSize = 28;
            GUI.skin.toggle.fontSize = 28;
        }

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
        Color old = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.10f, 0.10f, 0.14f, 0.98f);

        GUILayout.BeginHorizontal();

        GUILayout.BeginVertical(GUILayout.Width(Mathf.Max(260f, Screen.width * 0.20f)));
        GUI.backgroundColor = new Color(0.16f, 0.16f, 0.22f, 1f);
        GUILayout.Label("MODS", GUILayout.Height(40));

        List<string> mods = AndroidApi.GetModIds();
        if (string.IsNullOrEmpty(OverlayController.SelectedMod) && mods.Count > 0)
            OverlayController.SelectedMod = mods[0];

        for (int i = 0; i < mods.Count; i++)
        {
            string modId = mods[i];
            bool selected = string.Equals(modId, OverlayController.SelectedMod, StringComparison.OrdinalIgnoreCase);
            GUI.backgroundColor = selected
                ? new Color(0.28f, 0.45f, 0.75f, 1f)
                : new Color(0.20f, 0.20f, 0.27f, 1f);
            if (GUILayout.Button(AndroidApi.GetModName(modId), GUILayout.Height(54)))
                OverlayController.SelectedMod = modId;
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndVertical();

        GUILayout.BeginVertical();
        GUI.backgroundColor = new Color(0.12f, 0.12f, 0.16f, 1f);

        GUILayout.BeginHorizontal();
        string title = string.IsNullOrEmpty(OverlayController.SelectedMod)
            ? "Functions"
            : AndroidApi.GetModName(OverlayController.SelectedMod);
        GUILayout.Label(title, GUILayout.Height(40));
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("X", GUILayout.Width(36), GUILayout.Height(40)))
            OverlayController.Open = false;
        GUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(OverlayController.SelectedMod))
        {
            List<ActionItem> actions = AndroidApi.GetActions(OverlayController.SelectedMod);
            if (actions.Count == 0)
            {
                GUILayout.Label("这个 mod 没有注册功能。");
            }
            else
            {
                for (int i = 0; i < actions.Count; i++)
                {
                    ActionItem item = actions[i];
                    if (item.IsToggle)
                    {
                        bool value = item.Get();
                        GUI.backgroundColor = value
                            ? new Color(0.25f, 0.55f, 0.35f, 1f)
                            : new Color(0.22f, 0.22f, 0.30f, 1f);
                        string text = item.Label + (value ? "    [ON]" : "    [OFF]");
                        if (GUILayout.Button(text, GUILayout.Height(58))) item.Set(!value);
                    }
                    else
                    {
                        GUI.backgroundColor = new Color(0.22f, 0.22f, 0.30f, 1f);
                        if (GUILayout.Button(item.Label, GUILayout.Height(58)))
                        {
                            if (item.Run != null) item.Run();
                        }
                    }
                }
            }
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndVertical();

        GUILayout.EndHorizontal();
        GUI.backgroundColor = old;
        GUI.DragWindow(new Rect(0, 0, 1000, 26));
    }
}
