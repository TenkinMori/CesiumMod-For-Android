import sys
import lief

def main():
    if len(sys.argv) < 3:
        print("usage: patch_libmain.py <input libmain.so> <output libmain.so> [needed]")
        return 1
    src, dst = sys.argv[1], sys.argv[2]
    needed = sys.argv[3] if len(sys.argv) > 3 else "libcesium.so"
    binary = lief.parse(src)
    if needed not in binary.libraries:
        binary.add_library(needed)
    binary.write(dst)
    print("wrote", dst, "needed:", list(lief.parse(dst).libraries))
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
