using System;
using System.Collections.Generic;

namespace CesiumOverlay
{
    public sealed class OverlayItem
    {
        public string Id;
        public string Label;
        public Func<bool> Get;
        public Action<bool> Set;
        public Action Run;
        public bool IsToggle { get { return Get != null; } }
    }

    public static class OverlayApi
    {
        private static readonly List<OverlayItem> _items = new List<OverlayItem>();
        public static IReadOnlyList<OverlayItem> Items { get { return _items; } }

        public static void RegisterToggle(string id, string label, Func<bool> get, Action<bool> set)
        {
            _items.Add(new OverlayItem { Id = id, Label = label, Get = get, Set = set });
        }

        public static void RegisterButton(string id, string label, Action run)
        {
            _items.Add(new OverlayItem { Id = id, Label = label, Run = run });
        }

        public static void Clear() { _items.Clear(); }
    }
}
