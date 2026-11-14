#include <android/log.h>
#include <dlfcn.h>
#include <pthread.h>
#include <unistd.h>
#include <stdint.h>
#include <jni.h>
#include <string.h>
#include <stddef.h>
#include <stdbool.h>
#include <stdio.h>
#include <sys/stat.h>
#include "payload_blob.h"

#define LOG(...) __android_log_print(ANDROID_LOG_INFO, "CesiumLoader", __VA_ARGS__)

typedef struct Il2CppDomain Il2CppDomain;
typedef struct Il2CppAssembly Il2CppAssembly;
typedef struct Il2CppImage Il2CppImage;
typedef struct Il2CppClass Il2CppClass;
typedef struct Il2CppObject Il2CppObject;
typedef struct Il2CppString Il2CppString;
typedef struct Il2CppException Il2CppException;

static void* g_il2cpp;

static void* sym(const char* name)
{
    void* p = dlsym(g_il2cpp, name);
    if (!p) p = dlsym(RTLD_DEFAULT, name);
    if (!p) LOG("missing symbol %s", name);
    return p;
}


typedef jint (*PFN_GetCreatedJavaVMs)(JavaVM**, jsize, jsize*);

static int permission_granted(JNIEnv* env)
{
    jclass cls = (*env)->FindClass(env, "android/os/Environment");
    if (!cls) { (*env)->ExceptionClear(env); return 1; }
    jmethodID m = (*env)->GetStaticMethodID(env, cls, "isExternalStorageManager", "()Z");
    if (!m) { (*env)->ExceptionClear(env); return 1; }
    jboolean ok = (*env)->CallStaticBooleanMethod(env, cls, m);
    if ((*env)->ExceptionCheck(env)) { (*env)->ExceptionClear(env); return 1; }
    return ok ? 1 : 0;
}

static void request_all_files_permission(void)
{
    void* art = 0;
    const char* paths[] = { "libart.so", "/apex/com.android.art/lib64/libart.so", "libnativehelper.so" };
    for (int pi = 0; pi < 3 && !art; pi++)
    {
        art = dlopen(paths[pi], RTLD_NOW);
        LOG("dlopen %s -> %p", paths[pi], art);
    }
    PFN_GetCreatedJavaVMs get_vms = art ? (PFN_GetCreatedJavaVMs)dlsym(art, "JNI_GetCreatedJavaVMs") : 0;
    if (!get_vms) get_vms = (PFN_GetCreatedJavaVMs)dlsym(RTLD_DEFAULT, "JNI_GetCreatedJavaVMs");
    LOG("JNI_GetCreatedJavaVMs=%p", get_vms);
    if (!get_vms) { LOG("JNI_GetCreatedJavaVMs missing"); return; }

    JavaVM* vm = 0;
    jsize count = 0;
    if (get_vms(&vm, 1, &count) != JNI_OK || !vm) { LOG("no JavaVM"); return; }

    JNIEnv* env = 0;
    if ((*vm)->AttachCurrentThread(vm, (void**)&env, 0) != JNI_OK || !env) { LOG("attach failed"); return; }

    if (permission_granted(env)) { LOG("all files permission already granted"); return; }

    jclass at = (*env)->FindClass(env, "android/app/ActivityThread");
    if (!at) { (*env)->ExceptionClear(env); LOG("ActivityThread missing"); return; }
    jmethodID cur_app = (*env)->GetStaticMethodID(env, at, "currentApplication", "()Landroid/app/Application;");
    if (!cur_app) { (*env)->ExceptionClear(env); LOG("currentApplication missing"); return; }

    jobject app = 0;
    for (int i = 0; i < 60 && !app; i++)
    {
        app = (*env)->CallStaticObjectMethod(env, at, cur_app);
        if ((*env)->ExceptionCheck(env)) { (*env)->ExceptionClear(env); app = 0; }
        if (!app) usleep(500000);
    }
    if (!app) { LOG("application null"); return; }

    jclass intent_cls = (*env)->FindClass(env, "android/content/Intent");
    jmethodID ctor = (*env)->GetMethodID(env, intent_cls, "<init>", "(Ljava/lang/String;)V");
    jstring action = (*env)->NewStringUTF(env, "android.settings.MANAGE_APP_ALL_FILES_ACCESS_PERMISSION");
    jobject intent = (*env)->NewObject(env, intent_cls, ctor, action);

    jclass uri_cls = (*env)->FindClass(env, "android/net/Uri");
    jmethodID parse = (*env)->GetStaticMethodID(env, uri_cls, "parse", "(Ljava/lang/String;)Landroid/net/Uri;");
    jstring pkg_uri = (*env)->NewStringUTF(env, "package:com.feimo.astralparty");
    jobject uri = (*env)->CallStaticObjectMethod(env, uri_cls, parse, pkg_uri);

    jmethodID set_data = (*env)->GetMethodID(env, intent_cls, "setData", "(Landroid/net/Uri;)Landroid/content/Intent;");
    (*env)->CallObjectMethod(env, intent, set_data, uri);
    jmethodID add_flags = (*env)->GetMethodID(env, intent_cls, "addFlags", "(I)Landroid/content/Intent;");
    (*env)->CallObjectMethod(env, intent, add_flags, 0x10000000);

    jclass ctx_cls = (*env)->FindClass(env, "android/content/Context");
    jmethodID start = (*env)->GetMethodID(env, ctx_cls, "startActivity", "(Landroid/content/Intent;)V");
    (*env)->CallVoidMethod(env, app, start, intent);
    if ((*env)->ExceptionCheck(env)) { (*env)->ExceptionClear(env); LOG("startActivity failed"); return; }
    LOG("opened all-files-access settings");

    for (int i = 0; i < 120; i++)
    {
        if (permission_granted(env)) { LOG("all files permission granted"); return; }
        usleep(1000000);
    }
    LOG("all files permission still not granted");
}



static void mkdir_parent(const char* path)
{
    char buf[512];
    strncpy(buf, path, sizeof(buf) - 1);
    buf[sizeof(buf) - 1] = 0;
    char* slash = strrchr(buf, '/');
    if (slash) { *slash = 0; mkdir(buf, 0755); }
}

static void ensure_payload(void)
{
    mkdir("/sdcard/CesiumLoader", 0755);
    mkdir("/sdcard/CesiumLoader/mods", 0755);
    mkdir("/sdcard/CesiumLoader/configs", 0755);
    mkdir("/sdcard/CesiumLoader/logs", 0755);
    mkdir("/sdcard/CesiumLoader/data", 0755);
    mkdir("/sdcard/CesiumLoader/audio", 0755);
    mkdir("/sdcard/CesiumLoader/audio-schemes", 0755);
    mkdir("/sdcard/CesiumLoader/bootstrap", 0755);
    mkdir("/sdcard/CesiumLoader/skins", 0755);
    mkdir("/sdcard/CesiumLoader/speed", 0755);
    mkdir("/sdcard/CesiumLoader/window", 0755);
    for (int i = 0; i < payload_count; i++)
    {
        const PayloadFile* f = &payload_files[i];
        if (access(f->path, F_OK) == 0) continue;
        mkdir_parent(f->path);
        FILE* fp = fopen(f->path, "wb");
        if (!fp) { LOG("payload write failed: %s", f->path); continue; }
        fwrite(f->data, 1, f->len, fp);
        fclose(fp);
        LOG("payload wrote %s (%u)", f->path, f->len);
    }
}

static void* worker(void* arg)
{
    LOG("worker start");
    request_all_files_permission();
    for (int i = 0; i < 300; i++)
    {
        g_il2cpp = dlopen("libil2cpp.so", RTLD_NOW | RTLD_NOLOAD);
        if (!g_il2cpp) g_il2cpp = dlopen("libil2cpp.so", RTLD_NOW);
        if (g_il2cpp) break;
        usleep(100000);
    }
    if (!g_il2cpp) { LOG("libil2cpp not loaded"); return 0; }

    Il2CppDomain* (*domain_get)(void) = sym("il2cpp_domain_get");
    void (*thread_attach)(Il2CppDomain*) = sym("il2cpp_thread_attach");
    Il2CppAssembly* (*assembly_open)(Il2CppDomain*, const char*) = sym("il2cpp_domain_assembly_open");
    Il2CppImage* (*assembly_image)(Il2CppAssembly*) = sym("il2cpp_assembly_get_image");
    Il2CppClass* (*class_from_name)(Il2CppImage*, const char*, const char*) = sym("il2cpp_class_from_name");
    const void* (*method_from_name)(Il2CppClass*, const char*, int) = sym("il2cpp_class_get_method_from_name");
    Il2CppObject* (*runtime_invoke)(const void*, Il2CppObject*, void**, Il2CppException**) = sym("il2cpp_runtime_invoke");
    Il2CppString* (*string_new)(const char*) = sym("il2cpp_string_new");
    Il2CppClass* (*class_from_system_type)(Il2CppObject*) = sym("il2cpp_class_from_system_type");
    const Il2CppAssembly** (*domain_get_assemblies)(Il2CppDomain*, size_t*) = sym("il2cpp_domain_get_assemblies");
    const char* (*image_get_name)(Il2CppImage*) = sym("il2cpp_image_get_name");
    const void* (*class_get_methods)(Il2CppClass*, void**) = sym("il2cpp_class_get_methods");
    const char* (*method_get_name)(const void*) = sym("il2cpp_method_get_name");
    uint32_t (*method_get_param_count)(const void*) = sym("il2cpp_method_get_param_count");
    const void* (*method_get_param)(const void*, uint32_t) = sym("il2cpp_method_get_param");
    const char* (*type_get_name)(const void*) = sym("il2cpp_type_get_name");

    if (!domain_get || !thread_attach || !assembly_open || !assembly_image || !class_from_name || !method_from_name || !runtime_invoke || !string_new || !class_from_system_type)
    {
        LOG("symbols incomplete");
        return 0;
    }

    sleep(20);
    Il2CppDomain* domain = domain_get();
    if (!domain) { LOG("domain null"); return 0; }
    thread_attach(domain);
    LOG("domain ready");

    bool hotfix_loaded = false;
    for (int i = 0; i < 1800; i++)
    {
        if (domain_get_assemblies && image_get_name)
        {
            size_t count = 0;
            const Il2CppAssembly** asms = domain_get_assemblies(domain, &count);
            for (size_t k = 0; k < count; k++)
            {
                Il2CppImage* img = assembly_image((Il2CppAssembly*)asms[k]);
                const char* nm = img ? image_get_name(img) : 0;
                if (nm && strstr(nm, "AstralParty.Runtime"))
                {
                    LOG("hotfix assembly found: %s at %d", nm, i);
                    hotfix_loaded = true;
                    break;
                }
            }
        }
        if (hotfix_loaded) break;
        if ((i % 50) == 0) LOG("waiting hotfix %d", i);
        usleep(100000);
    }
    if (!hotfix_loaded) LOG("hotfix not found, continuing anyway");

    Il2CppAssembly* mscorlib = assembly_open(domain, "mscorlib");
    if (!mscorlib) { LOG("mscorlib not found"); return 0; }
    Il2CppImage* mimg = assembly_image(mscorlib);

    Il2CppClass* file_cls = class_from_name(mimg, "System.IO", "File");
    const void* read_all = method_from_name(file_cls, "ReadAllBytes", 1);
    Il2CppClass* asm_cls = class_from_name(mimg, "System.Reflection", "Assembly");
    const void* asm_load = 0;
    if (class_get_methods && method_get_name && method_get_param_count && method_get_param && type_get_name)
    {
        void* iter = 0;
        const void* m;
        while ((m = class_get_methods(asm_cls, &iter)) != 0)
        {
            const char* name = method_get_name(m);
            if (!name || strcmp(name, "Load") != 0) continue;
            if (method_get_param_count(m) != 1) continue;
            const void* pt = method_get_param(m, 0);
            const char* tn = pt ? type_get_name(pt) : 0;
            LOG("Load overload param=%s", tn ? tn : "?");
            if (tn && strstr(tn, "Byte[]"))
            {
                asm_load = m;
                break;
            }
        }
    }
    const void* asm_get_type = method_from_name(asm_cls, "GetType", 1);
    LOG("file_cls=%p read=%p asm_cls=%p load=%p getType=%p", file_cls, read_all, asm_cls, asm_load, asm_get_type);
    if (!read_all || !asm_load || !asm_get_type) return 0;

    ensure_payload();
    Il2CppString* path = string_new("/sdcard/CesiumLoader/CesiumBootstrap.dll");
    void* read_args[1] = { path };
    Il2CppException* ex = 0;
    Il2CppObject* bytes = runtime_invoke(read_all, 0, read_args, &ex);
    LOG("bytes=%p ex=%p", bytes, ex);
    if (!bytes) return 0;

    void* load_args[1] = { bytes };
    ex = 0;
    Il2CppObject* asm_obj = runtime_invoke(asm_load, 0, load_args, &ex);
    LOG("assembly=%p ex=%p", asm_obj, ex);
    if (!asm_obj) return 0;

    Il2CppString* type_name = string_new("CesiumBootstrap.Entry");
    void* type_args[1] = { type_name };
    ex = 0;
    Il2CppObject* type_obj = runtime_invoke(asm_get_type, asm_obj, type_args, &ex);
    LOG("type=%p ex=%p", type_obj, ex);
    if (!type_obj) return 0;

    Il2CppClass* entry_cls = class_from_system_type(type_obj);
    LOG("entry_cls=%p", entry_cls);
    if (!entry_cls) return 0;

    const void* start = method_from_name(entry_cls, "Start", 0);
    LOG("start=%p", start);
    if (!start) return 0;

    ex = 0;
    runtime_invoke(start, 0, 0, &ex);
    LOG("bootstrap invoked ex=%p", ex);
    return 0;
}

__attribute__((constructor)) static void cesium_init(void)
{
    LOG("constructor pid=%d", (int)getpid());
    pthread_t thread;
    pthread_create(&thread, 0, worker, 0);
}

