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
        for key, title in (("DynastyBranches", "Dynasty Branches"), ("RoyalAuthority", "Royal Authority")):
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
        royal = table({"RoyalAuthority": mods["RoyalAuthority"]})
        self.assertIn("[Steam 订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3861146188)", royal)
        self.assertNotIn("3860981534", royal)

    def test_retired_release_is_not_a_build_target(self):
        mods = catalog(self.root)
        self.assertNotIn("MilitaryIntel", mods)
        self.assertNotIn("Modules/MilitaryIntel/", table(mods))
        self.assertIn("GUI/Prefabs/RoyalAuthorityPanel.xml", mods["RoyalAuthority"]["resources"])

    def test_retired_module_requires_an_active_successor(self):
        path = self.root / "compatibility.json"
        db = json.loads(path.read_text(encoding="utf8"))
        db["retired"]["MilitaryIntel"] = "Missing"
        path.write_text(json.dumps(db), encoding="utf8")
        with self.assertRaisesRegex(ValueError, "invalid retired module"):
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

    def test_royal_prefab_required(self):
        mod = catalog(self.root)["RoyalAuthority"]
        (mod["path"] / "GUI/Prefabs/RoyalAuthorityPanel.xml").unlink()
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
        resource = "GUI/Prefabs/Fixture.xml"
        (folder / resource).parent.mkdir(parents=True, exist_ok=True)
        (folder / resource).write_text("<Prefab><Window><Widget/></Window></Prefab>", encoding="utf8")
        db["mods"].append(dict(original, id="CatalogFixture", name="Fixture", resources=[resource]))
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
            self.assertEqual(z.read("Modules/CatalogFixture/" + resource), (folder / resource).read_bytes())
            self.assertIn("Modules/CatalogFixture/README.md", z.namelist())
            self.assertIn("Modules/CatalogFixture/README.en.md", z.namelist())
            self.assertFalse(any("DynastyBranches" in p for p in z.namelist()))
        self.assertFalse((self.root / archive(mods["DynastyBranches"])).exists())


if __name__ == "__main__":
    unittest.main()
