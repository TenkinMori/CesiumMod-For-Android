using System;
using System.IO;
using System.Reflection;
using System.Text;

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
            _root = "/sdcard/Android/data/com.feimo.astralparty/files/CesiumLoader";
            _mods = Path.Combine(_root, "mods");
            Directory.CreateDirectory(_root);
            Directory.CreateDirectory(_mods);

            AppDomain.CurrentDomain.AssemblyResolve += Resolve;

            StringBuilder log = new StringBuilder();
            log.AppendLine("bootstrap " + DateTime.UtcNow.ToString("o"));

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

            string[] files;
            try { files = Directory.GetFiles(_mods, "*.dll"); }
            catch (Exception e) { files = new string[0]; log.AppendLine("list error: " + e.Message); }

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


