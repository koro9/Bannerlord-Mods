"""Build the release archive after compiling the Release configuration."""
import hashlib
import re
import xml.etree.ElementTree as ET
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

root = Path(__file__).resolve().parent
manifest = root / 'Modules/DynastyBranches/SubModule.xml'
mod = ET.parse(manifest).getroot()
version = mod.find('Version').get('value')
source = (root / 'src/Compatibility.cs').read_text(encoding='utf8')
game = re.search(r'GameVersion = "([0-9.]+)"', source)[1]
build = re.search(r'ReferenceBuild = (\d+)', source)[1]
refs = ET.parse(root / 'src/DynastyBranches.csproj').findall('.//PackageReference')
def check(ok, reason):
    if not ok:
        raise SystemExit(reason)
expected = {f'Bannerlord.ReferenceAssemblies.{part}' for part in ('Core','Native','SandBox')}
check({r.get('Include') for r in refs if r.get('Version') == f'[{game}.{build}]'} == expected, 'Reference version mismatch')
check(re.fullmatch(r'v\d+\.\d+\.\d+', version), 'Invalid module version')
check(f'AssemblyVersion("{version[1:]}.0")' in (root / 'src/Entry.cs').read_text(encoding='utf8'), 'Assembly version mismatch')
check(mod.find('Id').get('value') == 'DynastyBranches' and mod.find('.//SubModuleClassType').get('value') == 'DynastyBranches.Entry', 'Module identity mismatch')
dll = root / 'src/bin/Release/net472/DynastyBranches.dll'
check(mod.find('.//DLLName').get('value') == dll.name and dll.read_bytes()[:2] == b'MZ', 'DLL mismatch')
check(all(p.stat().st_mtime <= dll.stat().st_mtime for p in (root / 'src').glob('*.cs')), 'Rebuild the DLL first')
readme = root / '安装与测试.txt'
guide = readme.read_text(encoding='utf8')
check(version[1:] in guide and f'v{game}.{build}' in guide, 'Guide mismatch')
out = root / 'dist' / f'DynastyBranches-{version}-BL{game}.zip'
out.parent.mkdir(exist_ok=True)
files = {
    manifest.relative_to(root).as_posix(): manifest,
    'Modules/DynastyBranches/bin/Win64_Shipping_Client/' + dll.name: dll,
    readme.name: readme,
}
with ZipFile(out, 'w') as z:
    for name, path in files.items():
        content = path.read_bytes()
        check(not any(token in content for token in (b'/Users/', b'/private/tmp/', b'/home/', b'C:\\Users\\')), 'Local path in ' + name)
        info = ZipInfo(name, date_time=(2026, 12, 18, 0, 0, 0))
        info.create_system = 3
        info.external_attr = 0o100644 << 16
        z.writestr(info, content, compress_type=ZIP_DEFLATED)
with ZipFile(out) as z:
    check(z.testzip() is None and len(z.namelist()) == 3, 'Bad release archive')
digest = hashlib.sha256(out.read_bytes()).hexdigest()
out.with_suffix('.zip.sha256').write_text(f'{digest}  {out.name}\n', encoding='utf8')
print(out.name, digest)
