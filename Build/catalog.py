"""Read the mod catalog and validate it against source and release metadata."""
import json
import re
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
REPO = "https://github.com/koro9/Bannerlord-Mods"
SEMVER = r"[0-9]+\.[0-9]+\.[0-9]+"


def check(value, message):
    if not value:
        raise ValueError(message)


def load(path):
    data = json.loads(path.read_text(encoding="utf-8"))
    check(data["schemaVersion"] == 1, f"Unsupported schema in {path}")
    return data


def tag_for(mod):
    return f"{mod['id']}-v{mod['version']}-bl{mod['patch']}"


def archive(mod):
    return f"{mod['id']}-v{mod['version']}-BL{mod['patch']}.zip"


def catalog(root=ROOT):
    records = load(root / "mods.json")["mods"]
    db = load(root / "compatibility.json")
    mods = {item["id"]: item for item in records}
    check(mods and len({key.casefold() for key in mods}) == len(records), "Missing or duplicate mod ID")
    on_disk = {p.name for p in (root / "Modules").iterdir() if p.is_dir() and not p.name.startswith(".")
               and not (p.name in db.get("retired", {}) and not (p / "SubModule.xml").exists())}
    check(on_disk == set(mods) == set(db["targets"]), "Module folders, mods.json and targets differ")
    retired = db.get("retired", {})
    for old, successor in retired.items():
        check(old not in mods and successor in mods, f"{old}: invalid retired module")
    tags = set()
    for release in db["releases"]:
        check((release["id"] in mods or release["id"] in retired) and release["tag"] not in tags, "Unknown mod or duplicate tag")
        check(re.fullmatch(r"[a-f0-9]{64}", release["sha256"]), "Invalid SHA-256")
        check(re.fullmatch(SEMVER, release["version"]) and re.fullmatch(SEMVER + r"\.\d+", release["game"]), "Invalid release")
        rel = dict(release, patch=release["game"].rsplit(".", 1)[0])
        legacy = (rel["id"], rel["version"], rel["game"], rel["tag"]) == (
            "DynastyBranches", "0.1.1", "1.5.7.125802", "v0.1.1-bl1.5.7")
        check(legacy or release["tag"] == tag_for(rel), "Unexpected release tag")
        tags.add(release["tag"])
    for key, mod in mods.items():
        check(re.fullmatch(r"[A-Za-z][A-Za-z0-9_]*", key), "Invalid mod ID")
        check(re.fullmatch(SEMVER, mod["version"]), f"{key}: invalid version")
        check(mod["status"] in ("alpha", "beta", "stable"), f"{key}: invalid status")
        if "workshopId" in mod:
            check(re.fullmatch(r"[1-9][0-9]*", mod["workshopId"]), f"{key}: invalid Workshop ID")
        check(key not in mod["dependencies"] and set(mod["dependencies"]) <= set(mods), f"{key}: invalid dependencies")
        target = db["targets"][key]
        check(target["platform"] == "Win64_Shipping_Client", f"{key}: unsupported platform")
        check(target["save"]["grade"] in ("A","B","C","D","unverified"), f"{key}: unknown save grade")
        check(re.fullmatch(SEMVER + r"\.\d+", target["game"]), f"{key}: invalid game build")
        mod.update(target)
        mod["patch"], mod["build"] = mod["game"].rsplit(".", 1)
        matches = [r for r in db["releases"] if r["id"] == key and r["version"] == mod["version"] and r["game"] == mod["game"]]
        check(len(matches) < 2, f"{key}: multiple release records")
        mod["release"] = matches[0] if matches else None
        mod["path"] = root / "Modules" / key
        validate(mod)
    return mods


def validate(m):
    key, path, version = m["id"], m["path"], m["version"]
    resources = m.get("resources", [])
    check(isinstance(resources, list) and len(resources) == len(set(resources)), f"{key}: invalid resources")
    extra = {}
    if key == "CustomEliteTroops":
        extra = {"ModuleData/cet_troops.xml": "NPCCharacters", "Settings.xml": "CustomEliteTroops"}
        required = set(extra) | {"GUI/Prefabs/EliteParty.xml", "GUI/Prefabs/EliteWorkshop.xml"}
        check(required <= set(resources), f"{key}: incomplete resource list")
    for resource in resources:
        check(resource in extra or re.fullmatch(r"GUI/Prefabs/[A-Za-z0-9_]+\.xml", resource), f"{key}: invalid prefab path")
        file = path / resource
        check(file.is_file() and file.resolve() == path.resolve() / resource, f"{key}: missing or linked prefab or data file")
        root = ET.parse(file).getroot()
        if resource in extra:
            check(root.tag == extra[resource], f"{key}: invalid data file")
        else:
            check(root.find("./Window/Widget") is not None, f"{key}: invalid prefab")
    src = path / "src"
    xml = ET.parse(path / "SubModule.xml")
    for selector, expected in [("Id", key), ("Version", "v" + version), (".//DLLName", key + ".dll"),
                               (".//SubModuleClassType", key + ".Entry")]:
        check(xml.find(selector).get("value") == expected, f"{key}: {selector} mismatch")
    proj = ET.parse(src / (key + ".csproj"))
    check(proj.findtext(".//AssemblyName") == key, f"{key}: DLL name")
    check(proj.findtext(".//BannerlordBuild") == m["game"], f"{key}: game references")
    check(proj.find("Import[@Project='../../../Shared/Bannerlord.props']") is not None, f"{key}: missing shared build settings")
    code = (src / "Compatibility.cs").read_text(encoding="utf-8")
    check(f'GameVersion = "{m["patch"]}"' in code and f'ReferenceBuild = {m["build"]};' in code, f"{key}: runtime target")
    check(f'AssemblyVersion("{version}.0")' in (src / "Entry.cs").read_text(encoding="utf-8"), f"{key}: assembly version")
    for filename, headings in (("README.md", ("## 功能介绍", "## 注意事项", "](README.en.md)")),
                               ("README.en.md", ("## Features", "## Important notes", "](README.md)"))):
        guide = path / filename
        check(guide.is_file(), f"{key}: missing {filename}")
        text = guide.read_text(encoding="utf-8")
        check(all(section in text for section in headings), f"{key}: missing content in {filename}")
        check("v" + version in text and "v" + m["game"] in text, f"{key}: outdated {filename}")
    for required in ("CHANGELOG.md", "tests/ScenarioTests.csproj"):
        check((path / required).is_file(), f"{key}: missing {required}")


def table(mods):
    rows = ["| 模组 | 功能 | 模组版本 | 游戏版本 | 旧档验证 | 获取方式 |",
            "| --- | --- | --- | --- | --- | --- |"]
    for m in mods.values():
        links = []
        if m.get("workshopId"):
            links.append(f"[Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id={m['workshopId']})")
        if m["release"]:
            url = REPO + "/releases/download/" + m["release"]["tag"] + "/" + archive(m)
            links.append(f"[下载 ZIP]({url})")
        download = "<br>".join(links) or f"[查看源码](Modules/{m['id']}/src)"
        grade = m["save"]["grade"]
        status = {"beta":"测试版", "alpha":"预览版", "stable":"正式版"}[m["status"]]
        if m.get("runtime") == "pending_test":
            status = "待测试"
        save = "待实测" if grade == "unverified" else grade + " 级"
        if grade == "unverified" and m["save"]["existingSave"] == "load_passed":
            save = "旧档载入通过"
            if m.get("testedVersion", m["version"]) != m["version"]:
                save = f"v{m['testedVersion']}<br>{save}"
        rows.append(f"| [{m['name']}](Modules/{m['id']}/README.md) · [English](Modules/{m['id']}/README.en.md) | {m['summary']} | v{m['version']}<br>{status} | v{m['patch']} | {save} | {download} |")
    return "\n".join(rows)


def sync_readme(mods, write=False):
    path = ROOT / "README.md"
    text = path.read_text(encoding="utf-8")
    start, end = "<!-- mods:start -->", "<!-- mods:end -->"
    check(text.count(start) == text.count(end) == 1 and text.index(start) < text.index(end), "Catalog markers")
    updated = text.split(start)[0] + start + "\n" + table(mods) + "\n" + end + text.split(end)[1]
    if write:
        path.write_text(updated, encoding="utf-8")
    else:
        check(text == updated, "Refresh the mod table with python3 Build/build.py --sync")
