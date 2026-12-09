"""Dependency-free packaging used locally and by GitHub Actions. No source files enter a package."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import plistlib
import re
import shutil
import subprocess
import sys
import tarfile
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
RIDS = ("win-x64", "osx-arm64", "osx-x64", "linux-x64")
VERSION = re.compile(r"\d+\.\d+\.\d+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?")


def run(*args, **kwargs):
    return subprocess.run(args, check=True, **kwargs)


def verify_or_sign_native(path):
    """Preserve embedded signatures; only unsigned dependencies need ad-hoc signing."""
    signature = subprocess.run(["codesign", "--display", str(path)], capture_output=True,
        text=True, env={**os.environ, "LC_ALL": "C"})
    if signature.returncode != 0:
        if "code object is not signed at all" not in signature.stderr:
            raise RuntimeError(f"Cannot inspect native signature for {path}: {signature.stderr.strip()}")
        run("codesign", "--sign", "-", str(path), stdout=subprocess.DEVNULL)
    # Never replace an existing invalid signature to make verification succeed.
    run("codesign", "--verify", "--strict", str(path))
    print("Verified native signature:", path.name, flush=True)


def version():
    ref = os.environ.get("GITHUB_REF", "")
    if ref.startswith("refs/tags/"):
        value = ref.removeprefix("refs/tags/v")
        if not VERSION.fullmatch(value):
            raise ValueError("Release tag must be vMAJOR.MINOR.PATCH, optionally with a prerelease suffix.")
        run("git", "merge-base", "--is-ancestor", "HEAD", "origin/main")
    else:
        value = "0.1.0-ci." + os.environ.get("GITHUB_RUN_NUMBER", "0")
    output = os.environ.get("GITHUB_OUTPUT")
    if output:
        with open(output, "a", encoding="utf-8") as stream:
            stream.write(f"version={value}\n")
    print(value)


def ignore_debug(directory, names):
    return [name for name in names if name.lower().endswith((".pdb", ".dbg", ".dsym"))]


def digest(path):
    result = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            result.update(block)
    return result.hexdigest()


def notices(destination, component):
    """Keep dependency license/notice files shipped by NuGet, including the bundled font."""
    project = "ChemSketch" if component == "desktop" else "src/ChemSketch.Api"
    assets = json.loads((ROOT / project / "obj/project.assets.json").read_text(encoding="utf-8"))
    folders = [Path(folder) for folder in assets["packageFolders"]]
    for library in assets["libraries"].values():
        if library.get("type") != "package":
            continue
        relative = library["path"]
        for folder in folders:
            package = folder / relative
            if not package.is_dir():
                continue
            for path in package.rglob("*"):
                if path.is_file() and any(word in path.name.lower() for word in ("license", "notice", "ofl")) and path.suffix.lower() in ("", ".txt", ".md"):
                    target = destination / relative / path.relative_to(package)
                    target.parent.mkdir(parents=True, exist_ok=True)
                    shutil.copy2(path, target)
            break


def instructions(rid, component):
    if component == "library":
        exe = "ChemSketch.Api.exe" if rid.startswith("win") else "./ChemSketch.Api"
        return f"Thư viện bài giảng ChemSketch\n\nChạy {exe}, giữ cửa sổ này mở rồi chọn Tệp → Thư viện bài giảng trong app.\nDịch vụ chỉ nghe localhost:5088; dữ liệu lưu trong thư mục dữ liệu người dùng, không nằm trong gói này.\nDừng bằng Ctrl+C. Không cần cài .NET.\n"
    start = "Giải nén toàn bộ thư mục rồi mở ChemSketch.exe. Không chạy trực tiếp bên trong ZIP."
    if rid.startswith("osx"):
        start = "Giải nén rồi kéo ChemSketch.app vào Applications. Bản hiện tại chưa được Apple notarize; nếu bị chặn, xem hướng dẫn mở app tại Settings → Privacy & Security sau khi kiểm tra đúng nguồn tải."
    elif rid.startswith("linux"):
        start = "Giải nén bằng tar -xzf, rồi chạy ./ChemSketch. Cần phiên desktop Linux có X11/Wayland và font hệ thống."
    return f"ChemSketch · Vẽ hóa học 2D\n\n{start}\nKhông cần cài .NET. Windows/macOS hiện chưa có chữ ký nhà phát hành xác minh.\n\nMở thư mục examples để thử mẫu SN2 và quinidine.\nTệp → Kiểu bản vẽ để chọn bản in đề thi, màu nguyên tố hoặc trình chiếu.\nVẽ/lưu/xuất chạy offline; tra PubChem cần mạng. Thư viện bài giảng dùng gói dịch vụ tùy chọn riêng.\n\nNguồn: https://github.com/Tienluat123/ChemSketch\nHướng dẫn: https://github.com/Tienluat123/ChemSketch#readme\n"


def pack(args):
    if not VERSION.fullmatch(args.version):
        raise ValueError("Invalid package version")
    source, output = args.input.resolve(), args.output.resolve()
    if output == source or source in output.parents:
        raise ValueError("Output must be outside the publish input directory")
    executable = "ChemSketch" if args.component == "desktop" else "ChemSketch.Api"
    suffix = ".exe" if args.rid.startswith("win") else ""
    if not (source / (executable + suffix)).is_file() or not (source / (executable + ".runtimeconfig.json")).is_file():
        raise ValueError("Input must be a published application directory")
    config = json.loads((source / (executable + ".runtimeconfig.json")).read_text(encoding="utf-8"))
    if not config["runtimeOptions"].get("includedFrameworks"):
        raise ValueError("Packages must be self-contained; publish with --self-contained true")
    dependencies = json.loads((source / (executable + ".deps.json")).read_text(encoding="utf-8"))
    if not dependencies["runtimeTarget"]["name"].endswith("/" + args.rid):
        raise ValueError("Published runtime does not match the requested package RID")
    output.mkdir(parents=True, exist_ok=True)
    product = "ChemSketch" if args.component == "desktop" else "ChemSketch-LessonLibrary"
    name = f"{product}-{args.version}-{args.rid}"
    with tempfile.TemporaryDirectory(prefix="chemsketch-package-") as temporary:
        package = Path(temporary) / name
        payload = package
        if args.rid.startswith("osx") and args.component == "desktop":
            payload = package / "ChemSketch.app/Contents/MacOS"
        shutil.copytree(source, payload, ignore=ignore_debug)
        if suffix == "":
            (payload / executable).chmod(0o755)
        if args.component == "desktop":
            shutil.copytree(ROOT / "examples", package / "examples")
        notices(package / "licenses", args.component)
        (package / "READ_ME.txt").write_text(instructions(args.rid, args.component), encoding="utf-8")
        (package / "VERSION.json").write_text(json.dumps({"version": args.version, "rid": args.rid,
            "component": args.component, "commit": os.environ.get("GITHUB_SHA", "local")}, indent=2), encoding="utf-8")
        if args.rid.startswith("osx") and args.component == "desktop":
            app = package / "ChemSketch.app"
            resources = app / "Contents/Resources"
            frameworks = app / "Contents/Frameworks"
            resources.mkdir(); frameworks.mkdir()
            # Managed DLLs are resources, not Apple code. Relative links keep .NET probing intact.
            for item in list(payload.iterdir()):
                if item.name == executable: continue
                destination = frameworks if item.suffix == ".dylib" else resources
                shutil.move(str(item), destination / item.name)
                item.symlink_to(Path("..") / destination.name / item.name)
                if destination == frameworks:
                    # The .NET host resolves the managed entry DLL to Resources before probing native files.
                    (resources / item.name).symlink_to(Path("..") / "Frameworks" / item.name)
            info = {"CFBundleName": "ChemSketch", "CFBundleDisplayName": "ChemSketch",
                "CFBundleIdentifier": "io.github.tienluat123.chemsketch", "CFBundleExecutable": "ChemSketch",
                "CFBundlePackageType": "APPL", "CFBundleShortVersionString": args.version.split("-")[0],
                "CFBundleVersion": args.version.split("-")[0], "LSMinimumSystemVersion": "15.0",
                "NSHighResolutionCapable": True}
            with (app / "Contents/Info.plist").open("wb") as stream:
                plistlib.dump(info, stream)
            # Ad-hoc signing preserves bundle integrity; it is not Developer ID signing/notarization.
            if sys.platform != "darwin":
                raise ValueError("Build macOS application bundles on macOS")
            for native in sorted(frameworks.glob("*.dylib")):
                verify_or_sign_native(native)
            run("codesign", "--force", "--sign", "-", "--entitlements", str(ROOT / "packaging/macos.entitlements"), str(payload / executable))
            run("codesign", "--force", "--sign", "-", str(app))
            run("codesign", "--verify", "--deep", "--strict", str(app))
        archive = output / (name + (".tar.gz" if args.rid.startswith("linux") else ".zip"))
        if args.rid.startswith("osx") and args.component == "desktop":
            run("ditto", "-c", "-k", "--keepParent", str(package), str(archive))
        elif archive.suffix == ".zip":
            with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as stream:
                for path in sorted(package.rglob("*")):
                    if path.is_file(): stream.write(path, path.relative_to(package.parent))
        else:
            with tarfile.open(archive, "w:gz") as stream:
                stream.add(package, arcname=name)
        if args.smoke:
            extracted = Path(temporary) / "verify"
            if args.rid.startswith("osx") and args.component == "desktop":
                extracted.mkdir()
                run("ditto", "-x", "-k", str(archive), str(extracted))
                run("codesign", "--verify", "--deep", "--strict", str(extracted / name / "ChemSketch.app"))
            elif archive.suffix == ".zip":
                with zipfile.ZipFile(archive) as stream: stream.extractall(extracted)
            else:
                with tarfile.open(archive) as stream:
                    if hasattr(tarfile, "data_filter"): stream.extractall(extracted, filter="data")
                    else: stream.extractall(extracted)  # Only the archive created immediately above.
            unpacked = extracted / name
            binary = unpacked / ("ChemSketch.app/Contents/MacOS" if args.rid.startswith("osx") and args.component == "desktop" else "") / (executable + suffix)
            if not suffix: binary.chmod(0o755)  # Python zip extraction does not restore mode bits.
            run(str(binary), "--check-installation", timeout=30)
        (output / (archive.name + ".sha256")).write_text(f"{digest(archive)}  {archive.name}\n", encoding="utf-8")
        print(f"{archive.name}: {archive.stat().st_size:,} bytes")


def release(args):
    directory = args.output.resolve()
    tag = os.environ["RELEASE_TAG"]
    if not tag.startswith("v") or not VERSION.fullmatch(tag[1:]): raise ValueError("Invalid release tag")
    archives = sorted([*directory.glob("*.zip"), *directory.glob("*.tar.gz")])
    expected = {f"{product}-{tag[1:]}-{rid}{'.tar.gz' if rid.startswith('linux') else '.zip'}"
        for product in ("ChemSketch", "ChemSketch-LessonLibrary") for rid in RIDS}
    if {path.name for path in archives} != expected:
        raise ValueError("Refusing to publish an incomplete release")
    for archive in archives:
        actual = digest(archive)
        if (directory / (archive.name + ".sha256")).read_text().strip() != f"{actual}  {archive.name}":
            raise ValueError("Checksum mismatch: " + archive.name)
    checksums = directory / "SHA256SUMS.txt"
    checksums.write_text("".join((directory / (p.name + ".sha256")).read_text() for p in archives), encoding="utf-8")
    notes = directory / "release-notes.md"
    notes.write_text(f"## ChemSketch {tag}\n\nTải gói **ChemSketch** đúng hệ điều hành/CPU; giải nén trước khi chạy. Không cần cài .NET.\n\n- Windows: `win-x64.zip` — mở ChemSketch.exe.\n- Mac Apple Silicon: `osx-arm64.zip`; Mac Intel: `osx-x64.zip` — kéo ChemSketch.app vào Applications.\n- Linux x64: `linux-x64.tar.gz` — chạy ./ChemSketch trong phiên desktop.\n- Gói **ChemSketch-LessonLibrary** chỉ cần khi dùng thư viện bài giảng cục bộ.\n\nCó mẫu và hướng dẫn trong từng gói. Chữ ký nhà phát hành/notarization chưa có; xem README trước khi mở. `SHA256SUMS.txt` dùng kiểm tra toàn vẹn tệp.\n", encoding="utf-8")
    existing = subprocess.run(["gh", "release", "view", tag, "--json", "isDraft"], capture_output=True, text=True)
    if existing.returncode == 0:
        if not json.loads(existing.stdout)["isDraft"]: raise ValueError("Published versions are immutable; use a new version tag")
    else:
        run("gh", "release", "create", tag, "--verify-tag", "--draft", "--title", "ChemSketch " + tag, "--notes-file", str(notes))
    run("gh", "release", "upload", tag, *(str(p) for p in [*archives, checksums]), "--clobber")
    flags = ("--prerelease", "--latest=false") if "-" in tag else ("--prerelease=false", "--latest")
    run("gh", "release", "edit", tag, "--draft=false", *flags)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("version")
    package = commands.add_parser("pack")
    package.add_argument("--input", type=Path, required=True)
    package.add_argument("--output", type=Path, required=True)
    package.add_argument("--rid", choices=RIDS, required=True)
    package.add_argument("--version", required=True)
    package.add_argument("--component", choices=("desktop", "library"), default="desktop")
    package.add_argument("--smoke", action="store_true")
    publish = commands.add_parser("release")
    publish.add_argument("--output", type=Path, required=True)
    arguments = parser.parse_args()
    if arguments.command == "version": version()
    elif arguments.command == "pack": pack(arguments)
    else: release(arguments)
