"""Audit tracked Unity YAML, asset GUIDs, and enabled scene order without importing the project."""
import argparse
from collections import Counter, defaultdict
from pathlib import Path
import re
import subprocess

GUID = re.compile(r"^guid:\s*(\w+)\b", re.M)
HEX_GUID = re.compile(r"[a-f0-9]{32}")
PPOINTER = re.compile(r"\{fileID:\s*(-?\d+)(?:,\s*guid:\s*([\w]+),\s*type:\s*\d+)?\}")
OBJECT_ID = re.compile(r"^--- !u!\d+ &(-?\d+)\b", re.M)
BUILD_SCENE = re.compile(r"^  - enabled: ([01])\n    path: (.+)\n    guid: (\w+)", re.M)
YAML_EXTENSIONS = {".unity", ".prefab", ".mat", ".anim", ".controller",
                   ".overrideController", ".asset", ".mixer", ".playable"}


def git_paths(*args):
    return {entry.decode() for entry in subprocess.check_output(["git", *args]).split(b"\0") if entry}


def project_text(paths):
    """Read from disk first; HEAD is the source for files omitted by sparse checkout."""
    process = subprocess.Popen(["git", "cat-file", "--batch"], stdin=subprocess.PIPE, stdout=subprocess.PIPE)
    try:
        for path in sorted(paths):
            file = Path(path)
            if file.suffix not in YAML_EXTENSIONS and file.suffix != ".meta":
                continue
            if file.is_file():
                data = file.read_bytes()
            else:
                process.stdin.write(("HEAD:" + path + "\n").encode())
                process.stdin.flush()
                header = process.stdout.readline().split()
                if len(header) != 3 or header[-1] == b"missing":
                    continue
                data = process.stdout.read(int(header[-1]))
                process.stdout.read(1)
            if file.suffix == ".meta" or data.startswith(b"%YAML"):
                yield path, data.decode("utf-8-sig")
    finally:
        process.stdin.close()
        process.stdout.close()
        process.wait()


def audit(package_roots):
    paths = {path for path in git_paths("ls-files", "-z", "--cached", "--others", "--exclude-standard")
             if path.startswith(("Assets/", "ProjectSettings/", "Packages/"))}
    paths -= git_paths("diff", "--diff-filter=D", "--name-only", "-z", "HEAD")
    issues, local_guids, yamls = [], defaultdict(list), {}
    package_guids = set()
    for folder in package_roots:
        if not folder.is_dir():
            raise ValueError(f"Package directory does not exist: {folder}")
        for meta in folder.rglob("*.meta"):
            match = GUID.search(meta.read_text(encoding="utf-8-sig"))
            if match:
                package_guids.add(match[1])

    for path, text in project_text(paths):
        if not path.endswith(".meta"):
            yamls[path] = text
            continue
        match = GUID.search(text)
        if not match or not HEX_GUID.fullmatch(match[1]):
            issues.append(f"{path}: invalid or missing asset GUID")
        else:
            local_guids[match[1]].append(path[:-5])

    for path in sorted(paths):
        if path.startswith("Assets/") and not path.endswith(".meta") and path + ".meta" not in paths:
            issues.append(f"{path}: no .meta file")
    for guid, assets in local_guids.items():
        if len(assets) > 1:
            issues.append(f"{guid}: duplicate asset GUID ({', '.join(assets)})")

    refs, unresolved = 0, Counter()
    for path, text in yamls.items():
        objects = set(OBJECT_ID.findall(text))
        for ref in PPOINTER.finditer(text):
            refs += 1
            file_id, guid = ref.groups()
            if file_id == "0":
                continue
            if guid:
                if not HEX_GUID.fullmatch(guid):
                    issues.append(f"{path}: malformed referenced GUID {guid}")
                elif guid not in local_guids and guid not in package_guids and not guid.startswith("0" * 16):
                    unresolved[path, guid] += 1
            elif file_id not in objects:
                issues.append(f"{path}: undefined local fileID {file_id}")
    enabled = []
    for on, path, guid in BUILD_SCENE.findall(yamls.get("ProjectSettings/EditorBuildSettings.asset", "")):
        if on == "1":
            enabled.append(Path(path).stem)
        if local_guids.get(guid) != [path] or path not in paths:
            issues.append(f"{path}: scene in Build Settings does not match project GUID")
    if not enabled or enabled[0] != "MainMenu" or not {"Intro", "Childhood"}.issubset(enabled):
        issues.append(f"Unexpected build scene sequence: {enabled}")

    for (path, guid), count in sorted(unresolved.items()):
        issues.append(f"{path}: unknown GUID {guid} ({count} references); verify package roots are complete")

    for issue in issues:
        print(issue)
    print(f"{len(yamls)} Unity YAML files; {len(local_guids)} project GUIDs; "
          f"{len(package_guids)} package GUIDs; {refs} object references; {len(issues)} issues")
    return 1 if issues else 0


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--package-root", type=Path, action="append", default=[],
                        help="Directory holding the project's Unity package .meta files; may be repeated")
    args = parser.parse_args()
    raise SystemExit(audit(args.package_root))
