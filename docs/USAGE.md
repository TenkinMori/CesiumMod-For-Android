# 使用说明

## 一、选哪个包

| 包 | 包名 | 用途 |
| --- | --- | --- |
| 普通版 | `com.feimo.astralparty` | 替换官方客户端，只能装一个 |
| **共存版 / 吉星派对MOD版** | `com.feimo.astralparty.cesium` | 和官方客户端同时存在，推荐 |

共存版和官方版可以同时装，互不影响；MOD 版有自己的热更目录。

## 二、安装

1. 下载 `MOD.apk`（Release 里的附件）；
2. 直接安装（共存版不需要卸载官方客户端）；
3. 首次启动如果提示「所有文件访问」，点允许；
   - 没有弹窗就到：设置 → 应用 → 吉星派对MOD版 → 特殊权限 → 所有文件访问 → 允许
   - 或 `adb shell appops set com.feimo.astralparty.cesium MANAGE_EXTERNAL_STORAGE allow`
4. 用**手机号登录**（TapTap 登录会因签名校验失败）；
5. 首次进游戏会下载一次热更（约 6 GB），之后不用再下。

### 不想重新下热更

如果手机上已经有官方客户端的热更，并且有 root/ADB：

```bash
adb shell su -c "cp -r /sdcard/Android/data/com.feimo.astralparty/files/. /sdcard/Android/data/com.feimo.astralparty.cesium/files/"
```

或者把已有热更目录直接推到 MOD 版目录：

```powershell
adb push D:\CesiumHotfix/. /sdcard/Android/data/com.feimo.astralparty.cesium/files/
```

## 三、悬浮窗

进游戏后，屏幕左侧会出现你设置的头像按钮：

- **拖动**：按住图标移动位置；
- **点一下**：打开/关闭面板；
- 面板左侧是已加载的 MOD；
- 点某个 MOD，右侧显示它注册的功能；
- 开关显示 `[ON]` / `[OFF]`，点一下切换。

面板右上角 `X` 关闭，标题栏可以拖动整个窗口。

## 四、MOD 和配置放哪

```
/sdcard/CesiumLoader/
├─ mods/
│  ├─ NoBotMod/NoBotMod.dll
│  └─ CharacterTransparencyMod/CharacterTransparencyMod.dll
└─ configs/
   ├─ NoBotMod.json
   └─ CharacterTransparencyMod.json
```

- **每个 mod 一个文件夹**；
- 配置统一放在 `configs/<mod>.json`；
- 改完配置重启游戏生效；
- `/sdcard/CesiumLoader` 首次启动会自动创建，不需要手动放文件。

## 五、更新

以后更新 MOD 版：

```powershell
adb install -r MOD.apk
```

或者直接点 APK 覆盖安装。因为包名和签名不变，热更、登录状态都会保留。

## 六、自己写 MOD

引用：

- `CesiumLoader.SDK.dll`
- `CesiumAndroidApi.dll`

示例：

```csharp
using CesiumAndroid;
using CesiumLoader.SDK.Mods;

public sealed class MyMod : ModBase
{
    private bool _on;

    public override void OnInitialize()
    {
        AndroidApi.RegisterToggle("MyMod", "my.on", "我的开关",
            () => _on,
            v => { _on = v; AndroidApi.Log("on=" + v); });
    }
}
```

编译后放：

```
/sdcard/CesiumLoader/mods/MyMod/MyMod.dll
```

详细接口见 `CesiumLoader-Android-MOD` 仓库的 `docs/ANDROID-API.md`。

## 七、日志和排查

| 文件 | 内容 |
| --- | --- |
| `/sdcard/CesiumLoader/bootstrap.log` | loader 加载了哪些 mod |
| `/sdcard/CesiumLoader/developer.log` | mod 自己写的日志 |
| `/sdcard/CesiumLoader/logs/` | SDK 日志 |

常见问题：

- **没有悬浮窗**：确认 `mods/CesiumOverlayMod/CesiumOverlayMod.dll` 存在，且 `bootstrap.log` 里有 `loaded: CesiumOverlayMod`；
- **mod 没生效**：看 `bootstrap.log` 是否 `ok`，以及 `developer.log` 有没有报错；
- **启动黑屏**：首次热更未完成，或权限没给；
- **TapTap 登录失败**：正常，重签名导致，用手机号登录。

## 八、限制

- 仅 arm64-v8a、Android 8+；
- TapTap 登录不可用；
- 包内有 Themis 反作弊，使用 mod 有封号风险；
- 游戏每次大版本更新，需要重新做一版 APK。
