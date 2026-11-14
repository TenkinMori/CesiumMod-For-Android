using System;
using CesiumAndroid;
using CesiumLoader.SDK.Mods;

public static class ModEntry
{
    public static void Main()
    {
        ModBase.Run(new AndroidSampleMod());
    }
}

public sealed class AndroidSampleMod : ModBase
{
    private bool _enabled;

    public override string Name { get { return "Android Sample"; } }
    public override string Version { get { return "0.1.0"; } }

    public override void OnInitialize()
    {
        AndroidApi.Log("[sample] init, android=" + AndroidApi.IsAndroid + ", screen=" + AndroidApi.ScreenWidth + "x" + AndroidApi.ScreenHeight);

        AndroidApi.RegisterToggle("AndroidSampleMod", "sample.enabled", "Sample Toggle", () => _enabled, value =>
        {
            _enabled = value;
            AndroidApi.Log("[sample] toggle=" + value);
        });

        AndroidApi.RegisterButton("AndroidSampleMod", "sample.log", "Sample Log", () =>
        {
            AndroidApi.Log("[sample] button pressed");
        });
    }
}

