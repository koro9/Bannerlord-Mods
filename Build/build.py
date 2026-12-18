"""Validate the catalog, compile and test selected modules, and create individual archives."""
import argparse
import subprocess
import sys
from catalog import ROOT, catalog, check, sync_readme, tag_for
from package import package


def build(mod, source, verify):
    folder = mod["path"]
    for project in (folder / "src" / (mod["id"] + ".csproj"), folder / "tests/ScenarioTests.csproj"):
        cmd = ["dotnet", "build", str(project), "-c", "Release", "--nologo", "-warnaserror", "-p:UseSharedCompilation=false"]
        if source:
            cmd.extend(["--source", source, "-p:NuGetAudit=false"])
        subprocess.run(cmd, check=True)
    subprocess.run(["dotnet", str(folder / "tests/bin/Release/net8.0/ScenarioTests.dll")], check=True)
    digest = package(mod, ROOT / "dist")
    if verify:
        check(mod["release"] and mod["release"]["sha256"] == digest, "Release digest mismatch")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("module", nargs="?", help="Omit to build every module")
    parser.add_argument("--source", help="Use a local NuGet feed for offline builds")
    parser.add_argument("--verify-release", action="store_true", help="Compare ZIP with catalog under the original toolchain")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--sync", action="store_true", help="Update README catalog only")
    mode.add_argument("--check", action="store_true", help="Validate only")
    mode.add_argument("--tag", help="Build only the module matching a new release tag")
    args = parser.parse_args()
    mods = catalog()
    sync_readme(mods, args.sync)
    if args.sync or args.check:
        return
    if args.tag:
        check(not args.module, "Use either a module name or a tag")
        selected = [m for m in mods.values() if tag_for(m) == args.tag]
        check(len(selected) == 1, "Tag must match a module and its versions exactly")
    elif args.module:
        check(args.module in mods, "Unknown module: " + args.module)
        selected = [mods[args.module]]
    else:
        selected = mods.values()
    for mod in selected:
        build(mod, args.source, args.verify_release)


if __name__ == "__main__":
    try:
        main()
    except (ValueError, KeyError, OSError, subprocess.CalledProcessError) as exc:
        sys.exit(str(exc))
