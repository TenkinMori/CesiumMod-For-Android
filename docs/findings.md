# Android 实机结论

测试设备：小米平板 24018RPACC，Android 16，arm64-v8a

游戏：`com.feimo.astralparty` 3.3.0（TapTap 渠道），单 base.apk，约 394 MB

## 注入

- APK 的 `libmain.so` 只有 6.7 KB，在其中加 `DT_NEEDED libcesium.so` 即可让 linker 在启动时加载我们的库。
- `libil2cpp.so` 导出 `il2cpp_*` 符号，可在 native 里 `dlopen` + `dlsym` 调用。
- 构造函数执行时 il2cpp 还未初始化，直接调 `il2cpp_domain_get` 会崩；需要等一段时间（实测 20 秒）或等到 `AstralParty.Runtime` 程序集出现。
- 加载 bootstrap 前轮询 `il2cpp_domain_get_assemblies`，找到 `AstralParty.Runtime.dll` 后再继续，否则 SDK 加载会报 `TypeLoadException`。

## 托管加载

- `Assembly.Load(byte[])` 在 HybridCLR 下可用，但 `il2cpp_class_get_method_from_name(Assembly, "Load", 1)` 会先拿到 `Load(string)`，必须按参数类型找 `System.Byte[]` 重载。
- `Assembly.GetType(string, bool)` 被裁剪，改用 `GetTypes()` 遍历。
- bootstrap 里的 `Assembly.Load` 可以加载 sdcard 上的 DLL，并执行 `Main()`。
- `CesiumLoader.SDK` 2.x 可加载，`ModBase.Run` 的 `OnInitialize` 正常触发。

## 兼容的 PC mod（实测）

- NoBotMod：可接管 `StartGameC2S`（probe 看到 `NoBotMod.NoBotStartGameRPC`），单人开房不补人机。
- LanguageUnlockMod / MapPeekMod / CombatOddsMod：加载成功，启动不崩（功能待逐项确认）。

## 崩溃

一次性加载 18 个 PC mod 后出现 native SIGSEGV，tombstone 栈在 `libil2cpp.so`，不是 loader。
逐个排查中；依赖 Windows API / 桌面资源 / 音频 / 卡面的 mod 风险最高。

## 限制

- TapTap 登录校验签名，重签名后不可用；手机号登录正常。
- 包内有 `libthemis.so` 反作弊，当前未拦截，但不保证后续。
- 游戏更新需重新重打包。

