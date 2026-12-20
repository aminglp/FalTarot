"""Create new Windows and Git-source archives from a local Tarot checkout."""
from pathlib import Path
from hashlib import sha256
from zipfile import ZipFile, ZIP_DEFLATED, ZIP_STORED
import argparse
import json

ROOT = Path(__file__).resolve().parents[2]
DELIVERY = ROOT / "Delivery"
RUNTIME = DELIVERY / "LocalAI"
PLAYER = DELIVERY / "Windows-v5"
DOCS = DELIVERY / "Docs"
TOOLS = DELIVERY / "Tools"
MODEL = json.loads((ROOT / "Assets/Tarot/Data/Synthesis.json").read_text(encoding="utf-8"))["model"]


def digest(file):
    checksum = sha256()
    with file.open("rb") as stream:
        for chunk in iter(lambda: stream.read(4 * 1024 * 1024), b""):
            checksum.update(chunk)
    return checksum.hexdigest()


def tree(folder):
    if not folder.is_dir():
        raise FileNotFoundError(folder)
    for file in sorted(folder.rglob("*")):
        if file.is_file() and "DoNotShip" not in file.as_posix() and ".git" not in file.parts:
            yield file


def shared_docs(source):
    readme = ROOT / "README.md"
    yield (readme if readme.exists() else DOCS / "Edition5/README.md"), "README.md"
    for doc in ["RESEARCH.md", "artwork.json", "HandPrompt.txt", "ScenePrompts.txt",
                *sorted(p.name for p in DOCS.glob("*-LICENSE.txt"))]:
        yield DOCS / doc, ("Delivery/Docs/" if source else "Docs/") + doc


def unity_files():
    for name in [".gitignore", ".gitattributes"]:
        path = ROOT / name
        yield (path if path.exists() else TOOLS / "GitV5" / name), name
    for folder in ["Assets", "Packages", "ProjectSettings"]:
        for path in tree(ROOT / folder):
            yield path, path.relative_to(ROOT).as_posix()
    for name in ["ImportModel.ps1", "package_v5.py"]:
        yield TOOLS / name, "Delivery/Tools/" + name
    for path in sorted(RUNTIME.iterdir()):
        if path.is_file() and (path.name.startswith("LICENSE") or
                               path.name == "llama-completion.exe" or path.suffix == ".dll"):
            yield path, path.relative_to(ROOT).as_posix()
    for path in tree(ROOT / "Media"):
        yield path, path.relative_to(ROOT).as_posix()
    yield from shared_docs(True)


def player_files():
    if digest(RUNTIME / MODEL) != digest(PLAYER / "LocalAI" / MODEL):
        raise ValueError("Build does not contain the source model")
    for path in tree(PLAYER):
        yield path, path.relative_to(PLAYER).as_posix()
    yield from shared_docs(False)


def archive(kind):
    target = DELIVERY / ("FalTarot-" + kind + "-v5.zip")
    source = kind == "Unity"
    entries = list(unity_files() if source else player_files())
    names = {name for _, name in entries}
    required = ({"Assets/Tarot/Scenes/ReadingRoom.unity", "Assets/Tarot/Data/TarotSettings.asset",
                 "Packages/com.nosuchstudio.rtltmpro/package.json", "Packages/manifest.json",
                 "ProjectSettings/ProjectVersion.txt", ".gitignore", ".gitattributes",
                 "Delivery/LocalAI/llama-completion.exe", "Delivery/Tools/ImportModel.ps1"}
                if source else {"FalTarot.exe", "UnityPlayer.dll", "FalTarot_Data/level0",
                                "LocalAI/" + MODEL, "LocalAI/llama-completion.exe",
                                "FalTarot_Data/Managed/Tarot.LocalAI.dll"})
    if len(entries) != len(names) or required - names:
        raise ValueError(f"Duplicate or missing files: {required - names}")
    for path, name in entries:
        if not path.is_file() or not path.resolve().is_relative_to(ROOT):
            raise ValueError(name)
        if path.name == "Journal.json" or path.suffix in {".gbnf", ".part", ".log", ".pfx", ".keystore"}:
            raise ValueError("Unexpected file: " + name)
        if source and (path.stat().st_size >= 100_000_000 or ".gguf" in name or path.name.startswith(".env")):
            raise ValueError("Check Git file: " + name)
    if source:
        for folder, count in [("Cards", 78), ("Spreads", 18)]:
            if sum(n.startswith("Assets/Tarot/Data/" + folder + "/") and n.endswith(".asset")
                   for n in names) != count:
                raise ValueError("Incomplete catalog: " + folder)
    with ZipFile(target, "x", ZIP_DEFLATED, compresslevel=6, allowZip64=True) as bundle:
        for path, name in entries:
            bundle.write(path, name, compress_type=ZIP_STORED if path.suffix == ".gguf" else ZIP_DEFLATED)
    with ZipFile(target) as bundle:
        if set(bundle.namelist()) != names or bundle.testzip() is not None:
            raise ValueError("Archive verification failed")
    print(target.name, len(names), "files", target.stat().st_size, "bytes SHA256", digest(target), flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--only", choices=["Unity", "Windows"])
    selection = parser.parse_args().only
    for build in ([selection] if selection else ["Unity", "Windows"]):
        archive(build)
