using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Collections.Generic;

namespace CesiumBootstrap
{
    public static class Entry
    {
        private static string _root;
        private static string _mods;

        public static void Start()
        {
            try { Run(); }
            catch (Exception e)
            {
                try { File.WriteAllText("/sdcard/Android/data/com.feimo.astralparty/files/CesiumLoader/bootstrap_error.txt", e.ToString()); } catch { }
            }
        }

        private static void Run()
        {
            try
            {
                Directory.CreateDirectory("/sdcard/CesiumLoader");
                File.WriteAllText("/sdcard/CesiumLoader/outer_ok.txt", "outer ok " + DateTime.UtcNow.ToString("o"));
            }
            catch (Exception e)
            {
                try { File.WriteAllText("/sdcard/Android/data/com.feimo.astralparty/files/CesiumLoader/outer_error.txt", e.ToString()); } catch { }
            }
            _root = "/sdcard/CesiumLoader";
            _mods = Path.Combine(_root, "mods");
            Directory.CreateDirectory(_root);
            Directory.CreateDirectory(Path.Combine(_root, "logs"));
            Directory.CreateDirectory(Path.Combine(_root, "configs"));
            Directory.CreateDirectory(Path.Combine(_root, "data"));
            Directory.CreateDirectory(Path.Combine(_root, "audio"));
            Directory.CreateDirectory(Path.Combine(_root, "audio-schemes"));
            Directory.CreateDirectory(Path.Combine(_root, "bootstrap"));
            Directory.CreateDirectory(Path.Combine(_root, "skins"));
            Directory.CreateDirectory(Path.Combine(_root, "speed"));
            Directory.CreateDirectory(Path.Combine(_root, "window"));
            Directory.CreateDirectory(_mods);

            // 把 mods/<mod>/config.json 迁到 configs/<mod>.json，让配置都在外面
            try
            {
                foreach (string dir in Directory.GetDirectories(_mods))
                {
                    string inner = Path.Combine(dir, "config.json");
                    if (!File.Exists(inner)) continue;
                    string name = Path.GetFileName(dir);
                    string outer = Path.Combine(Path.Combine(_root, "configs"), name + ".json");
                    if (!File.Exists(outer)) File.Copy(inner, outer);
                    File.Move(inner, inner + ".bak");
                }
            }
            catch { }

            Environment.SetEnvironmentVariable("CESIUM_LOADER_DIR", _root);
            Environment.SetEnvironmentVariable("CESIUM_MODS_DIR", _mods);
            Environment.SetEnvironmentVariable("CESIUM_LOG_DIR", Path.Combine(_root, "logs"));
            Environment.SetEnvironmentVariable("CESIUM_SDK_DIR", _root);
            Environment.SetEnvironmentVariable("CESIUM_GAME_DIR", _root);
            Environment.SetEnvironmentVariable("CESIUM_AUDIO_DIR", Path.Combine(_root, "audio"));

            AppDomain.CurrentDomain.AssemblyResolve += Resolve;


            StringBuilder log = new StringBuilder();
            log.AppendLine("bootstrap " + DateTime.UtcNow.ToString("o"));

            string apiPath = Path.Combine(_root, "CesiumAndroidApi.dll");
            if (File.Exists(apiPath))
            {
                try
                {
                    Assembly api = Assembly.Load(File.ReadAllBytes(apiPath));
                    log.AppendLine("api loaded: " + api.FullName);
                    int apiTypes = 0;
                    foreach (Type t in api.GetTypes()) apiTypes++;
                    log.AppendLine("api types: " + apiTypes);
                }
                catch (Exception e) { log.AppendLine("api error: " + e); }
            }

            string sdkPath = Path.Combine(_root, "CesiumLoader.SDK.dll");
            if (File.Exists(sdkPath))
            {
                try
                {
                    Assembly sdk = Assembly.Load(File.ReadAllBytes(sdkPath));
                    log.AppendLine("sdk loaded: " + sdk.FullName);
                    Type modBase = null;
                    foreach (Type t in sdk.GetTypes())
                    {
                        if (t.FullName == "CesiumLoader.SDK.Mods.ModBase") { modBase = t; break; }
                    }
                    log.AppendLine("ModBase: " + (modBase != null ? modBase.FullName : "not found"));
                }
                catch (Exception e) { log.AppendLine("sdk error: " + e); }
            }
            else
            {
                log.AppendLine("sdk missing: " + sdkPath);
            }

            List<string> files = new List<string>();
            try
            {
                files.AddRange(Directory.GetFiles(_mods, "*.dll"));
                foreach (string dir in Directory.GetDirectories(_mods))
                    files.AddRange(Directory.GetFiles(dir, "*.dll"));
            }
            catch (Exception e) { log.AppendLine("list error: " + e.Message); }
            files.Sort(StringComparer.OrdinalIgnoreCase);

            foreach (string file in files)
            {
                try
                {
                    Assembly asm = Assembly.Load(File.ReadAllBytes(file));
                    log.AppendLine("loaded: " + asm.FullName);
                    foreach (Type type in asm.GetTypes())
                    {
                        MethodInfo main = type.GetMethod("Main",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                        if (main == null) continue;
                        try
                        {
                            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                            {
                                if (a.GetName().Name != "CesiumAndroidApi") continue;
                                Type apiType = a.GetType("CesiumAndroid.AndroidApi");
                                MethodInfo setMod = apiType != null ? apiType.GetMethod("SetCurrentMod") : null;
                                if (setMod != null) setMod.Invoke(null, new object[] { Path.GetFileName(Path.GetDirectoryName(file)) == Path.GetFileName(_mods) ? Path.GetFileNameWithoutExtension(file) : Path.GetFileName(Path.GetDirectoryName(file)) });
                                break;
                            }
                        }
                        catch { }

                        log.AppendLine("invoke: " + type.FullName + ".Main");
                        try { main.Invoke(null, null); log.AppendLine("ok: " + type.FullName); }
                        catch (Exception e) { log.AppendLine("invoke error: " + e); }
                    }
                }
                catch (Exception e)
                {
                    log.AppendLine("load error: " + file + " -> " + e);
                }
            }

            File.WriteAllText(Path.Combine(_root, "bootstrap.log"), log.ToString());
        }


        private static void ExtractPayload()
        {
            try
            {
                Assembly self = typeof(Entry).Assembly;
                File.AppendAllText(Path.Combine(_root, "extract_debug.txt"), "payload start " + self.FullName + "\n");
                File.AppendAllText(Path.Combine(_root, "extract_debug.txt"), "sdk " + (self.GetManifestResourceStream("CesiumLoader.SDK.dll") != null) + "\n");
                Extract(self, "CesiumLoader.SDK.dll", Path.Combine(_root, "CesiumLoader.SDK.dll"));
                Extract(self, "CesiumAndroidApi.dll", Path.Combine(_root, "CesiumAndroidApi.dll"));
                Extract(self, "overlay.png", Path.Combine(_root, "overlay.png"));
                ExtractMod(self, "mod.CesiumOverlayMod.dll");
                ExtractMod(self, "mod.CharacterTransparencyMod.dll");
                ExtractMod(self, "mod.AndroidSampleMod.dll");
            }
            catch (Exception e) { try { File.AppendAllText(Path.Combine(_root, "bootstrap.log"), "extract error: " + e + "\n"); } catch { } }
        }

        private static void Extract(Assembly self, string resource, string path)
        {
            try
            {
                if (File.Exists(path)) return;
                using (Stream s = self.GetManifestResourceStream(resource))
                {
                    if (s == null) { try { File.AppendAllText(Path.Combine(_root, "extract_debug.txt"), "missing " + resource + "\n"); } catch { } return; }
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    using (FileStream f = File.Create(path)) s.CopyTo(f);
                }
            }
            catch (Exception e) { try { File.AppendAllText(Path.Combine(_root, "extract_debug.txt"), "payload error " + e + "\n"); } catch { } }
        }

        private static void ExtractMod(Assembly self, string resource)
        {
            try
            {
                string file = resource.Substring(4);
                string name = Path.GetFileNameWithoutExtension(file);
                string dir = Path.Combine(_mods, name);
                Extract(self, resource, Path.Combine(dir, file));
            }
            catch { }
        }

        private static Assembly Resolve(object sender, ResolveEventArgs args)
        {
            try
            {
                string name = new AssemblyName(args.Name).Name;
                string[] dirs = { _root, _mods };
                foreach (string dir in dirs)
                {
                    string path = Path.Combine(dir, name + ".dll");
                    if (File.Exists(path)) return Assembly.Load(File.ReadAllBytes(path));
                }
            }
            catch { }
            return null;
        }
    }
}






