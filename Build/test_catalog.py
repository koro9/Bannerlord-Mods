"""Exercise the multi-module layout with a throwaway second module."""
import json
import shutil
import tempfile
import unittest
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
