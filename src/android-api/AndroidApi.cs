using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CesiumAndroid
{
    public sealed class ActionItem
    {
        public string Id;
        public string Label;
        public Func<bool> Get;
        public Action<bool> Set;
        public Action Run;
        public bool IsToggle { get { return Get != null; } }
    }

    /// <summary>
    /// Android 端开发者接口。mod 引用 CesiumAndroidApi.dll 后即可使用。
    /// </summary>
    public static class AndroidApi
    {
        public const string Root = "/sdcard/CesiumLoader";

        private static readonly List<ActionItem> _actions = new List<ActionItem>();

        public static bool IsAndroid
        {
            get { return Application.platform == RuntimePlatform.Android; }
        }

        public static string ModsDirectory { get { return Path.Combine(Root, "mods"); } }
        public static string ConfigDirectory { get { return Path.Combine(Root, "configs"); } }
        public static string LogPath { get { return Path.Combine(Root, "developer.log"); } }

        public static float ScreenWidth { get { return Screen.width; } }
        public static float ScreenHeight { get { return Screen.height; } }

        /// <summary>可用开关/按钮；悬浮窗 mod 会读取这个列表。</summary>
        public static List<ActionItem> Actions { get { return _actions; } }

        public static void RegisterToggle(string id, string label, Func<bool> get, Action<bool> set)
        {
            _actions.Add(new ActionItem { Id = id, Label = label, Get = get, Set = set });
            Log("[api] toggle " + id);
        }

        public static void RegisterButton(string id, string label, Action run)
        {
            _actions.Add(new ActionItem { Id = id, Label = label, Run = run });
            Log("[api] button " + id);
        }

        public static void ClearActions()
        {
            _actions.Clear();
        }

        public static void Log(string message)
        {
            try
            {
                Directory.CreateDirectory(Root);
                File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message + "\n");
            }
            catch { }
        }

        public static void LogError(string message)
        {
            Log("[error] " + message);
        }

        public static string ReadText(string relativePath)
        {
            try
            {
                string path = Path.Combine(Root, relativePath);
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception e)
            {
                LogError("ReadText " + relativePath + ": " + e.Message);
                return null;
            }
        }

        public static void WriteText(string relativePath, string contents)
        {
            try
            {
                string path = Path.Combine(Root, relativePath);
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, contents);
            }
            catch (Exception e)
            {
                LogError("WriteText " + relativePath + ": " + e.Message);
            }
        }

        public static string EnsureConfig(string name, string defaultJson)
        {
            string relative = Path.Combine("configs", name);
            string existing = ReadText(relative);
            if (existing != null) return existing;
            WriteText(relative, defaultJson);
            return defaultJson;
        }
    }
}
