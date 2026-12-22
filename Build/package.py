"""Package one compiled module. The archive contains no project source or sibling modules."""
import hashlib
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo
from catalog import archive, check


def package(mod, output):
    path, key = mod["path"], mod["id"]
    dll = path / "src/bin/Release/net472" / (key + ".dll")
    check(dll.read_bytes()[:2] == b"MZ", f"{key}: invalid DLL")
    prefix = "Modules/" + key + "/"
    files = {
        prefix + "SubModule.xml": path / "SubModule.xml",
        prefix + "bin/" + mod["platform"] + "/" + dll.name: dll,
        prefix + "README.md": path / "README.md",
        prefix + "README.en.md": path / "README.en.md",
    }
    if key == "RoyalAuthority":
        harmony = dll.with_name("0Harmony.dll")
        files[prefix + "bin/" + mod["platform"] + "/0Harmony.dll"] = harmony
        files[prefix + "Harmony.LICENSE.txt"] = path / "Harmony.LICENSE.txt"
    for resource in mod.get("resources", []):
        files[prefix + resource] = path / resource
    output.mkdir(exist_ok=True, parents=True)
    out = output / archive(mod)
    with ZipFile(out, "w") as z:
        for name, file in files.items():
            content = file.read_bytes()
            if key == "RoyalAuthority" and file == harmony:
                # The upstream binary contains its own build path. Require the exact NuGet bytes.
                check(hashlib.sha256(content).hexdigest() ==
                      "339c3f53f0873b2385638fe15743e1a8e04123d5d93b063d8118c59cf16bbec8",
                      "Expected Lib.Harmony 2.3.6 net472")
            else:
                check(not any(x in content for x in (b"/Users/", b"/private/tmp/", b"/home/", b"C:\\Users\\")), "Local path in " + name)
            info = ZipInfo(name, date_time=(2026, 12, 18, 0, 0, 0))
            info.create_system = 3
            info.external_attr = 0o100644 << 16
            z.writestr(info, content, compress_type=ZIP_DEFLATED)
    with ZipFile(out) as z:
        check(z.testzip() is None and z.namelist() == list(files), "Invalid release archive")
    digest = hashlib.sha256(out.read_bytes()).hexdigest()
    out.with_suffix(".zip.sha256").write_text(f"{digest}  {out.name}\n", encoding="utf-8")
    print(out.name, digest, flush=True)
    return digest
