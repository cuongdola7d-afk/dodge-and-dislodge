"""Offline asset/link checks. No Unity import, C# compilation, render or runtime claim."""
from pathlib import Path
from collections import Counter
import re
import struct
import xml.etree.ElementTree as ET

project = Path(__file__).resolve().parents[1]
assets = project / "Assets"
tree_path = assets / "M6b/UI/Match.uxml"
tree = ET.parse(tree_path)
nodes = [node for node in tree.iter() if "name" in node.attrib]
names = [node.attrib["name"] for node in nodes]
assert len(names) == len(set(names)), "Duplicate UXML names"
by_name = {node.attrib["name"]: node.tag.rsplit('}', 1)[-1] for node in nodes}
for node in tree.iter():
    if "src" in node.attrib:
        assert (tree_path.parent / node.attrib["src"]).is_file(), node.attrib["src"]
source = (assets / "Scripts/M6b/M6bMatchUi.cs").read_text(encoding="utf-8-sig")
literal_ids = set(re.findall(r'\b(?:E|L|Text|Show|Fill|Image)\("([\w-]+)"\s*[,)]', source))
literal_ids.update(re.findall(r'\.Q(?:<\w+>)?\("([\w-]+)"', source))
literal_ids.update(["left-hp", "right-hp"])
for prefix in ("left", "right"):
    literal_ids.update(prefix + suffix for suffix in ("-score", "-hp"))  # HUD v004: no in-match name labels
for prefix in ("q", "e"):
    literal_ids.update(prefix + suffix for suffix in ("-item", "-icon"))
for prefix in ("result-left", "result-right"):
    literal_ids.update(prefix + suffix for suffix in ("-name", "-score"))
literal_ids.update("dot-" + str(i) for i in range(3))
assert not literal_ids - set(names), "Unbound UI IDs: " + str(literal_ids - set(names))
for kind, name in re.findall(r'\.Q<(Button|Slider)>\("([\w-]+)"', source):
    assert by_name[name] == kind, (name, kind, by_name[name])
assert 'art-reference' not in tree_path.read_text(), "Mockups must not be runtime screens"
print(f"PASS XML: {len(names)} unique named elements; {len(literal_ids)} runtime element links; relative style and typed controls")

new_files = list((assets / "Scripts/M6b").glob("*.cs")) + list((assets / "M6b/UI").glob("*.uxml")) + list((assets / "M6b/UI").glob("*.uss")) + list((assets / "Editor").glob("M6b*.cs"))
new_dirs = [assets / "Scripts/M6b", assets / "M6b", assets / "M6b/UI"]
guids = Counter()
for meta in assets.rglob("*.meta"):
    match = re.search(r'^guid: ([0-9a-f]{32})$', meta.read_text(encoding="utf-8-sig"), re.M)
    if match:
        guids[match[1]] += 1
for path in new_files + new_dirs:
    meta = Path(str(path) + ".meta")
    assert meta.exists(), f"Missing meta: {path}"
    guid = re.search(r'^guid: ([0-9a-f]{32})$', meta.read_text(), re.M)[1]
    assert guids[guid] == 1, f"GUID collision: {meta}"
    if path.suffix in (".uxml", ".uss"):
        expected = '13804' if path.suffix == '.uxml' else '12385'
        assert 'fileID: ' + expected in meta.read_text(), f"Wrong importer: {meta}"
print(f"PASS metadata: {len(new_files)} files + {len(new_dirs)} folders; no new GUID collision")

# Lexical delimiter sanity only: deliberately not described as C# syntax/type validation.
skip = re.compile(r'//[^\n]*|/\*.*?\*/|@"(?:[^"]|"")*"|"(?:\\.|[^"\\])*"|\x27(?:\\.|[^\x27\\])*\x27', re.S)
for path in new_files:
    if path.suffix not in ('.cs', '.uss'):
        continue
    text = skip.sub('', path.read_text(encoding='utf-8-sig'))
    stack = []
    for char in text:
        if char in '([{': stack.append(char)
        elif char in ')]}':
            assert stack and stack.pop() == {')': '(', ']': '[', '}': '{'}[char], f"Unbalanced delimiter: {path}"
    assert not stack, f"Unclosed delimiter: {path}"
print("PASS lexical delimiter scan (not C# compilation or USS import)")

refs = project / 'docs/art-reference/m6b'
for name in ('gameplay-hud','round-end','match-end','pause-menu','leave-confirmation','reconnecting','resume-countdown','connection-lost'):
    path = refs / (name + '.png')
    data = path.read_bytes()
    assert data[:8] == b'\x89PNG\r\n\x1a\n', path
    print('REFERENCE', path.relative_to(project), '%sx%s' % struct.unpack('>II', data[16:24]))

# Protocol: one Editor constant is the only source; every literal in C# and the built scene must match it.
const_re = re.compile(r'\bconst\s+ushort\s+ProtocolVersion\s*=\s*(\d+)\s*;')
literal_re = re.compile(r'ProtocolVersion\s*=\s*(\d+)|\bprotocol\s*(\d+)\b', re.I)
sources = sorted(assets.rglob("*.cs"))
definitions = []
for path in sources:
    for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
        for match in const_re.finditer(line):
            definitions.append((path, number, int(match[1])))
if len(definitions) != 1:
    found = ", ".join(f"{p.relative_to(project)}:{n} = {v}" for p, n, v in definitions) or "none"
    raise SystemExit(f"FAIL protocol: expected exactly one 'const ushort ProtocolVersion' in Assets, found {found}")
const_path, const_line, protocol = definitions[0]
const_where = f"{const_path.relative_to(project)}:{const_line}"
problems = []
for path in sources:
    for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
        for match in literal_re.finditer(line):
            if const_re.search(line) and path == const_path and number == const_line:
                continue
            value = int(match[1] or match[2])
            if value != protocol:
                problems.append(f"{path.relative_to(project)}:{number} declares protocol {value}")
scene_path = assets / "Scenes/M6bFrontend.unity"
scene_values = re.findall(r'^\s*ProtocolVersion:\s*(\d+)\s*$', scene_path.read_text(encoding="utf-8-sig"), re.M)
if len(scene_values) != 1:
    problems.append(f"{scene_path.relative_to(project)} has {len(scene_values)} ProtocolVersion fields (expected 1)")
elif int(scene_values[0]) != protocol:
    problems.append(f"{scene_path.relative_to(project)} NetworkConfig.ProtocolVersion: {scene_values[0]}")
if problems:
    for problem in problems:
        print(f"FAIL protocol: {problem}; expected {protocol} from {const_where}")
    raise SystemExit(1)
print(f"PASS protocol: {const_where} = {protocol}; no other C# literal differs; {scene_path.relative_to(project)} = {scene_values[0]}")
print('DONE: source/assets only. This script does not run Unity compile/import, runtime checks, rendering, build or two-PC GUI; see the PC verification report for separately executed results.')
