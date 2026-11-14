# Android 开发者接口（CesiumAndroidApi）

面向 CesiumLoader mod 作者：在 Android 端没有键盘/热键，需要通过悬浮窗或配置文件操作时，引用
`CesiumAndroidApi.dll` 即可。

## 引用方式

把 `CesiumAndroidApi.dll` 和 `CesiumLoader.SDK.dll` 放在 mod 编译引用目录，csproj：

```xml
<Reference Include="CesiumAndroidApi">
  <HintPath>libs\CesiumAndroidApi.dll</HintPath>
  <Private>false</Private>
</Reference>
```

设备上把 `CesiumAndroidApi.dll` 放到 `/sdcard/CesiumLoader/`，mod 放在 `mods/`。

## API

| 成员 | 说明 |
| --- | --- |
| `AndroidApi.IsAndroid` | 是否 Android 平台 |
| `AndroidApi.Root` | `/sdcard/CesiumLoader` |
| `AndroidApi.ModsDirectory` | `.../mods` |
| `AndroidApi.ConfigDirectory` | `.../configs` |
| `AndroidApi.Log(string)` | 追加到 `/sdcard/CesiumLoader/developer.log` |
| `AndroidApi.ReadText(relative)` | 读 `Root` 下文件 |
| `AndroidApi.WriteText(relative, text)` | 写 `Root` 下文件（自动建目录） |
| `AndroidApi.EnsureConfig(name, defaultJson)` | 不存在则创建默认配置 |
| `AndroidApi.RegisterToggle(id, label, get, set)` | 注册悬浮窗开关 |
| `AndroidApi.RegisterButton(id, label, action)` | 注册悬浮窗按钮 |
| `AndroidApi.Actions` | 已注册项（悬浮窗读取） |
| `AndroidApi.ScreenWidth/Height` | 当前分辨率 |

## 示例

```csharp
using CesiumAndroid;
using CesiumLoader.SDK.Mods;

public sealed class MyMod : ModBase
{
    private bool _enabled;

    public override void OnInitialize()
    {
        AndroidApi.Log("init on android=" + AndroidApi.IsAndroid);

        AndroidApi.RegisterToggle("my.enabled", "我的开关",
            () => _enabled,
            value =>
            {
                _enabled = value;
                AndroidApi.Log("enabled=" + value);
            });

        AndroidApi.RegisterButton("my.save", "保存配置", () =>
        {
            AndroidApi.WriteText("configs/my.json", "{\"enabled\":" + (_enabled ? "true" : "false") + "}");
        });
    }
}
```

注册后，悬浮窗 mod（`CesiumOverlayMod`）会自动在面板里生成对应开关/按钮。

## 迁移建议

- 依赖 `Input.GetKeyDown` 的热键，改成 `RegisterToggle`；
- 依赖 Windows 路径/注册表的代码，改成 `AndroidApi.ReadText/WriteText`；
- 桌面专属功能（窗口、变速、控制台）建议在 `IsAndroid` 时跳过，并在悬浮窗里说明不支持。

## 备注

- 需要 APK 的「所有文件访问」权限（loader 启动时会自动跳转授权）。
- `CesiumAndroidApi.dll` 不依赖 SDK，可以单独发给 mod 作者。
