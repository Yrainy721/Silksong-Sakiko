"""Read-only Sakiko v2.7.3 package check. No DLL is loaded."""
import argparse
import hashlib
from pathlib import Path
import zipfile

def check(ok, message):
    if not ok:
        raise SystemExit(message)

def digest(data):
    return hashlib.sha256(data).hexdigest()

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("zip", type=Path)
    parser.add_argument("--game", type=Path)
    parser.add_argument("--sums", type=Path)
    args = parser.parse_args()
    if args.sums:
        rows = [s.split(maxsplit=1) for s in args.sums.read_text(encoding="utf-8-sig").splitlines()]
        expected = [r[0].lower() for r in rows if len(r)==2 and r[1].lstrip("*")==args.zip.name]
        check(expected == [digest(args.zip.read_bytes())], "ZIP checksum missing or different")
    root = "BepInEx/plugins/SakikoMotion/"
    names = [root+"Sakiko.skr", root+"SakikoMotion.dll"]
    with zipfile.ZipFile(args.zip) as arc:
        check(sorted(arc.namelist()) == names, "Unexpected paths or duplicate entries")
        for name in names:
            check(arc.getinfo(name).file_size < 32*1024*1024, "Unexpected size")
            data = arc.read(name)
            if name.endswith(".skr"):
                check(data.startswith((b"SAKI0132", b"SAKI0240")) and data.endswith(b"DONE"), "Unexpected rig format")
            else:
                check(data.startswith(b"MZ"), "Invalid DLL header")
            if args.game:
                check((args.game/name).read_bytes()==data, "Installed file differs: "+name)
            print(digest(data), name)
    print("Package files OK. Gameplay has not been tested.")

if __name__ == "__main__":
    main()
