# 共存版（不同包名）

用于保留官方客户端，同时安装 mod 客户端。

- 官方：`com.feimo.astralparty`
- 共存版：`com.feimo.astralparty.cesium`

## 生成

1. apktool 解码官方 APK；
2. 修改 `AndroidManifest.xml`：
   - `package="com.feimo.astralparty.cesium"`
   - 所有 `android:authorities="com.feimo.astralparty.*"` 加 `.cesium`
   - `android:taskAffinity="com.feimo.astralparty.cesium"`
3. apktool 回编译；
4. 注入 `libmain.so` / `libcesium.so`；
5. 重签名。

## 说明

- 两个客户端可以同时安装、同时存在；
- 账号仍然手机号登录；
- 共存版有自己独立的 `Android/data/com.feimo.astralparty.cesium/files` 热更目录；
- 第一次进共存版仍要下载一次热更；之后覆盖安装共存版 APK 不会丢热更；
- 如果设备有 root，可以把官方热更目录复制到共存版目录，省掉第一次下载：

```bash
adb shell su -c "cp -r /sdcard/Android/data/com.feimo.astralparty/files/* /sdcard/Android/data/com.feimo.astralparty.cesium/files/"
```

- 悬浮窗/mod 目录仍然是共享的 `/sdcard/CesiumLoader`。
'
## 显示名称与图标

- `android:label="吉星派对MOD版"`
- `android:icon="@drawable/app_icon"`
- 把 `assets/overlay.png` 放到 `res/drawable-nodpi/app_icon.png`

重新编译、注入 `libmain.so` / `libcesium.so`、重签名即可。
'
