"""Exercise the multi-module layout with a throwaway second module."""
import json
import shutil
import tempfile
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path
from zipfile import ZipFile
from catalog import ROOT, archive, catalog, table, tag_for
from package import package


class CatalogTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        for name in ("mods.json", "compatibility.json"):
            shutil.copyfile(ROOT / name, self.root / name)
        shutil.copytree(ROOT / "Modules", self.root / "Modules", ignore=shutil.ignore_patterns("bin", "obj"))

    def test_launcher_manifests(self):
        mods = catalog(self.root)
        for key, title in (("DynastyBranches", "Dynasty Branches"), ("MilitaryIntel", "Military Intelligence")):
            with self.subTest(module=key):
                mod = mods[key]
                xml = ET.parse(mod["path"] / "SubModule.xml")
                # The Windows launcher font cannot display the Chinese title.
                self.assertEqual(xml.find("Name").get("value"), title)
                deps = xml.findall("./DependedModules/DependedModule")
                self.assertCountEqual([d.get("Id") for d in deps], ["Native", "SandBoxCore", "Sandbox"])
                for dep in deps:
                    self.assertEqual(dep.get("DependentVersion"), "v" + mod["patch"])
                    self.assertEqual(dep.get("Optional"), "false")

    def test_release_channel_and_game_patch_in_catalog(self):
        mod = catalog(self.root)["DynastyBranches"]
        mod["status"] = "stable"
        row = table({"DynastyBranches": mod})
        self.assertIn(f"v{mod['version']}<br>正式版 | v{mod['patch']} |", row)
        mod["status"] = "beta"
        self.assertIn("<br>测试版", table({"DynastyBranches": mod}))

    def test_workshop_link_is_specific_to_the_published_mod(self):
        mods = catalog(self.root)
        row = table({"DynastyBranches": mods["DynastyBranches"]})
        self.assertIn("[Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3860981534)", row)
        self.assertIn("[下载 ZIP]", row)
        self.assertNotIn("steamcommunity.com", table({"MilitaryIntel": mods["MilitaryIntel"]}))

    def test_merged_module_keeps_legacy_build_out_of_current_table(self):
        mods = catalog(self.root)
        mods["RoyalAuthority"]["release"] = None
        rows = table(mods)
        self.assertNotIn("Modules/MilitaryIntel/", rows)
        self.assertIn("Modules/RoyalAuthority/README.md", rows)
        self.assertIn("Modules/RoyalAuthority/src", rows)
        self.assertIn("[下载 ZIP]", table({"MilitaryIntel": mods["MilitaryIntel"]}))

    def test_invalid_replacement_cannot_hide_a_module(self):
        path = self.root / "mods.json"
        db = json.loads(path.read_text(encoding="utf8"))
        legacy = next(m for m in db["mods"] if m["id"] == "MilitaryIntel")
        for replacement in ("Missing", "MilitaryIntel"):
            with self.subTest(replacement=replacement):
                legacy["supersededBy"] = replacement
                path.write_text(json.dumps(db), encoding="utf8")
                with self.assertRaisesRegex(ValueError, "invalid replacement"):
                    catalog(self.root)

    def test_save_loading_does_not_imply_a_compatibility_grade(self):
        mod = catalog(self.root)["DynastyBranches"]
        mod["save"].update(grade="unverified", existingSave="load_passed")
        self.assertIn("旧档载入通过", table({"DynastyBranches": mod}))
        mod["save"]["existingSave"] = "pending_test"
        self.assertIn("待实测", table({"DynastyBranches": mod}))

    def test_missing_english(self):
        (self.root / "Modules/DynastyBranches/README.en.md").unlink()
        with self.assertRaisesRegex(ValueError, "missing README.en.md"):
            catalog(self.root)

    def test_missing_chinese(self):
        (self.root / "Modules/DynastyBranches/README.md").unlink()
        with self.assertRaisesRegex(ValueError, "missing README.md"):
            catalog(self.root)

    def test_duplicate(self):
        path = self.root / "mods.json"
        db = json.loads(path.read_text(encoding="utf8"))
        db["mods"].append(db["mods"][0])
        path.write_text(json.dumps(db), encoding="utf8")
        with self.assertRaisesRegex(ValueError, "duplicate"):
            catalog(self.root)

    def test_wrong_build(self):
        path = self.root / "compatibility.json"
        db = json.loads(path.read_text(encoding="utf8"))
        db["targets"]["DynastyBranches"]["game"] = "1.5.7.999999"
        path.write_text(json.dumps(db), encoding="utf8")
        with self.assertRaisesRegex(ValueError, "game references"):
            catalog(self.root)

    def test_intel_prefab(self):
        mod = catalog(self.root)["MilitaryIntel"]
        dll = mod["path"] / "src/bin/Release/net472/MilitaryIntel.dll"
        dll.parent.mkdir(parents=True)
        dll.write_bytes(b"MZ-test-only")
        package(mod, self.root)
        resource = "GUI/Prefabs/MilitaryIntelPanel.xml"
        with ZipFile(self.root / archive(mod)) as z:
            self.assertEqual(z.read("Modules/MilitaryIntel/" + resource), (mod["path"] / resource).read_bytes())
            self.assertEqual(len(z.namelist()), 5)
        (mod["path"] / resource).unlink()
        with self.assertRaisesRegex(ValueError, "missing or linked prefab"):
            catalog(self.root)

    def test_unsafe_resource(self):
        path = self.root / "mods.json"
        db = json.loads(path.read_text(encoding="utf8"))
        db["mods"][0]["resources"] = ["GUI/Prefabs/../../SubModule.xml"]
        path.write_text(json.dumps(db), encoding="utf8")
        with self.assertRaisesRegex(ValueError, "invalid prefab path"):
            catalog(self.root)

    def test_independent_archive(self):
        folder = self.root / "Modules/CatalogFixture"
        shutil.copytree(self.root / "Modules/DynastyBranches", folder)
        for path in list(folder.rglob("*")):
            if path.is_file():
                path.write_text(path.read_text(encoding="utf8").replace("DynastyBranches", "CatalogFixture"), encoding="utf8")
                if path.name == "DynastyBranches.csproj":
                    path.rename(path.with_name("CatalogFixture.csproj"))
        path = self.root / "mods.json"
        db = json.loads(path.read_text(encoding="utf8"))
        original = next(r for r in db["mods"] if r["id"] == "DynastyBranches")
        db["mods"].append(dict(original, id="CatalogFixture", name="Fixture"))
        path.write_text(json.dumps(db), encoding="utf8")
        path = self.root / "compatibility.json"
        db = json.loads(path.read_text(encoding="utf8"))
        db["targets"]["CatalogFixture"] = db["targets"]["DynastyBranches"]
        path.write_text(json.dumps(db), encoding="utf8")
        mods = catalog(self.root)
        mod = mods["CatalogFixture"]
        self.assertIsNone(mod["release"])
        self.assertNotEqual(tag_for(mod), tag_for(mods["DynastyBranches"]))
        self.assertIn("Modules/CatalogFixture/README.md", table(mods))
        dll = folder / "src/bin/Release/net472/CatalogFixture.dll"
        dll.parent.mkdir(parents=True)
        dll.write_bytes(b"MZ-test-only")
        package(mod, self.root)
        with ZipFile(self.root / archive(mod)) as z:
            self.assertIn("Modules/CatalogFixture/SubModule.xml", z.namelist())
            self.assertIn("Modules/CatalogFixture/README.md", z.namelist())
            self.assertIn("Modules/CatalogFixture/README.en.md", z.namelist())
            self.assertFalse(any("DynastyBranches" in p for p in z.namelist()))
        self.assertFalse((self.root / archive(mods["DynastyBranches"])).exists())


if __name__ == "__main__":
    unittest.main()
