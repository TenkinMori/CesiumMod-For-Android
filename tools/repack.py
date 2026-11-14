import sys
import zipfile
import os

def main():
    if len(sys.argv) < 5:
        print("usage: repack.py <base.apk> <patched libmain.so> <libcesium.so> <out.apk>")
        return 1
    base, libmain_path, libcesium_path, out = sys.argv[1:5]
    libmain = open(libmain_path, "rb").read()
    libcesium = open(libcesium_path, "rb").read()

    with zipfile.ZipFile(base) as zin, zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED, compresslevel=1) as zout:
        for item in zin.infolist():
            if item.filename == "lib/arm64-v8a/libcesium.so":
                continue
            data = zin.read(item.filename)
            if item.filename == "lib/arm64-v8a/libmain.so":
                data = libmain
            zout.writestr(item, data)
        zout.writestr("lib/arm64-v8a/libcesium.so", libcesium)

    print("wrote", out, os.path.getsize(out))
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
