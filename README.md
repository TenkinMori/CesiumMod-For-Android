> 悬浮窗、开发者接口和 mod 移植件已迁到新仓库：[CesiumLoader-Android-MOD](https://github.com/TenkinMori/CesiumLoader-Android-MOD)。本仓库保留加载器 / APK / 打包脚本。

# CesiumMod For Android

> **游戏：吉星派对（Astral Party）**
> 非 root / 不用 Shizuku 的 Android 端 CesiumLoader 方案

把 PC 端的 CesiumLoader 模组搬到 Android：重打包官方 APK，内置一个
`libcesium.so` 加载器，从 sdcard 读取 `CesiumBootstrap.dll` 和 `mods/*.dll`，
在游戏进程里加载并运行 `CesiumLoader.SDK` 模组。

## 当前状态（已验证）

- [x] 重签名 APK 可安装、启动，**手机号登录可用**（TapTap 登录会因签名校验失败）
- [x] `libcesium.so` 通过 `libmain.so` 的 `DT_NEEDED` 注入，构造函数执行
- [x] 等待 il2cpp 和 `AstralParty.Runtime` 就绪
- [x] 从 sdcard 读取 `CesiumBootstrap.dll` 并 `Assembly.Load`
- [x] bootstrap 枚举 `mods/*.dll`、加载、调用 `Main()`
- [x] `CesiumLoader.SDK` 2.x 加载成功，`ModBase.Run` / `OnInitialize` 正常
- [x] NoBot 模组在 Android 上接管 `StartGameC2S`（单人开房不补人机）\n- [x] 启动时自动跳转「所有文件访问」授权页（JNI，经 `libnativehelper.so` 取 JavaVM）

## 目录

```text
CesiumMod-For-Android/
├─ src/native/libcesium.c          原生 loader（等待 il2cpp，加载 bootstrap）
├─ src/bootstrap/                  CesiumBootstrap（加载 SDK 和 mods）
├─ tools/                          编译 / 改 libmain / 重打包脚本
├─ dist/                           预编译 libcesium.so / CesiumBootstrap.dll
└─ docs/                           实机结论与限制
```

'
完整使用说明见 [`docs/USAGE.md`](docs/USAGE.md)：
安装、共存版、悬浮窗操作、MOD/配置目录、覆盖更新、日志排查。
'
## 预编译安装包

- `CesiumMod-For-Android-3.3.0.apk`：重打包 + 重签名后的客户端（arm64-v8a，需手机号登录）
- `CesiumLoader.zip`：解压到手机存储根目录，得到 `/sdcard/CesiumLoader/`

安装：

1. 卸载官方「吉星派对」；
2. 安装 APK；
3. 把 `CesiumLoader` 解压到 `/sdcard/`；
4. 首次启动如果检测到没有「所有文件访问」权限，会自动跳到系统授权页；点允许即可
   （或 `adb shell appops set com.feimo.astralparty MANAGE_EXTERNAL_STORAGE allow`）；
5. 启动游戏，手机号登录；首次会重新下载约 6 GB 热更。

## 构建

### 1. 编译 loader

需要 Android NDK（r27 测试通过），以及一份官方 APK 里的 `libmain.so`：

```powershell
pwsh tools/build_native.ps1 -Ndk <NDK路径>
```

产物：`dist/libcesium.so`

### 2. 给 libmain.so 加依赖

```powershell
python tools/patch_libmain.py <原版libmain.so> <输出libmain.so>
```

会在 ELF 的 `DT_NEEDED` 里加 `libcesium.so`。

### 3. 重打包 APK

```powershell
python tools/repack.py <原版.apk> <patched libmain.so> dist/libcesium.so <输出.apk>
```

然后用任意方式重签名（本项目使用 uber-apk-signer 的 debug key 测试）：

```powershell
java -jar uber-apk-signer.jar -a <输出.apk> -o signed --allowResign
```

安装前先卸载官方包（签名不同），数据会清空；热更需要重新下载。

## 设备上的文件

```text
/sdcard/CesiumLoader/
├─ CesiumBootstrap.dll
├─ CesiumLoader.SDK.dll          （从 PC 的 AstralParty_ModLoader/sdk 复制）
└─ mods/
   ├─ NoBotMod.dll
   └─ ...
```

改 mod / 配置只动这个目录，不需要重新打包 APK。

> 注意：`/sdcard/CesiumLoader` 是公共目录，APK 需要声明 `MANAGE_EXTERNAL_STORAGE`，并在系统设置里授予「所有文件访问」权限（或 `adb shell appops set com.feimo.astralparty MANAGE_EXTERNAL_STORAGE allow`）。

## 开发者接口

- `src/android-api/` → `CesiumAndroidApi.dll`：Android 适配接口（路径、日志、配置、悬浮窗开关注册）
- `docs/ANDROID-API.md`：接口说明与示例
- `samples/AndroidSampleMod/`：最小示例 mod

```csharp
using CesiumAndroid;

AndroidApi.RegisterToggle("my.enabled", "我的开关", () => _enabled, v => _enabled = v);
AndroidApi.Log("hello android");
```

## 已知限制

1. **TapTap 登录不可用**：TapTap SDK 校验 APK 签名，重签名后登录失败；手机号登录正常。
2. **Themis 反作弊**：包里带 `libthemis.so`，目前启动/登录/加载 mod 未被拦截，但不保证后续版本或对局内不检测，有封号风险。
3. **PC mod 不能全部直接用**：依赖 Windows API、桌面资源、音频/卡面的 mod 需要 Android 适配；纯托管逻辑（如 NoBot）可以直接跑。
4. **每次游戏更新都要重新重打包**。
5. 仅测试于 `com.feimo.astralparty` 3.3.0 / Android 16 / arm64-v8a。

## 许可

MIT（见 `LICENSE`）。仅用于个人学习与单机/私人环境，使用风险自负。
'
## 自动创建 / 共存版

- loader 首次启动会在 `/sdcard/CesiumLoader` 自动释放 bootstrap、SDK、API、悬浮窗和示例 mod，不需要手动放文件；
- 共存版包名 `com.feimo.astralparty.cesium`，显示名「吉星派对MOD版」，可与官方客户端同时安装；
- 共存版更新直接覆盖安装，热更数据保留；详见 `docs/CLONE.md`。
'

