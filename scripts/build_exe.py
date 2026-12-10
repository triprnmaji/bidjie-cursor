"""
Build standalone one-file Bidjie.exe di ../dist/Bidjie.exe.
Mengemas semua 26 file .ani (terkompresi ZIP), preview.gif, app_config.txt, dan ikon app.ico
ke dalam satu executable WinForms bergaya pastel kawaii + ClickFX terintegrasi.
"""

from __future__ import annotations

import hashlib
import os
import shutil
import subprocess
import zipfile
from pathlib import Path

from PIL import Image, ImageDraw


SCRIPT_DIR = Path(__file__).resolve().parent
ROOT_DIR = SCRIPT_DIR.parent
ASSETS_DIR = ROOT_DIR / "assets"
DIST_DIR = ROOT_DIR / "dist"
BUILD_TMP = SCRIPT_DIR / "_build_tmp"


def find_csc() -> Path:
    win = Path(os.environ.get("WINDIR", r"C:\Windows"))
    for rel in (
        r"Microsoft.NET\Framework64\v4.0.30319\csc.exe",
        r"Microsoft.NET\Framework\v4.0.30319\csc.exe",
    ):
        p = win / rel
        if p.exists():
            return p
    raise FileNotFoundError("Compiler C# (.NET Framework csc.exe) tidak ditemukan.")


def find_compression_dlls(csc: Path) -> tuple[Path, Path]:
    fw_dir = csc.parent
    c1 = fw_dir / "System.IO.Compression.dll"
    c2 = fw_dir / "System.IO.Compression.FileSystem.dll"
    if not c1.exists() or not c2.exists():
        raise FileNotFoundError("System.IO.Compression*.dll tidak ditemukan di " + str(fw_dir))
    return c1, c2


def build_assets_zip(out_zip: Path) -> str:
    hasher = hashlib.sha256()
    ani_files = sorted(ASSETS_DIR.rglob("*.ani"))
    if not ani_files:
        raise FileNotFoundError("Tidak ada file .ani di " + str(ASSETS_DIR))

    with zipfile.ZipFile(out_zip, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        for p in ani_files:
            rel = p.relative_to(ASSETS_DIR).as_posix()
            data = p.read_bytes()
            hasher.update(rel.encode("utf-8"))
            hasher.update(data)
            zf.writestr(rel, data)
    return hasher.hexdigest()[:12]


def build_app_icon(out_ico: Path) -> None:
    pack = Image.open(ASSETS_DIR / "preview_pack.png").convert("RGBA")
    cell = pack.crop((0, 0, 96, 96))
    # Beri sudut membulat agar icon tampak seperti ikon aplikasi modern
    mask = Image.new("L", (96, 96), 0)
    ImageDraw.Draw(mask).rounded_rectangle([2, 2, 93, 93], radius=24, fill=255)
    cell.putalpha(mask)
    cell.save(out_ico, format="ICO", sizes=[(32, 32), (48, 48), (64, 64)])


def main() -> None:
    csc = find_csc()
    comp_dll, comp_fs_dll = find_compression_dlls(csc)

    if BUILD_TMP.exists():
        shutil.rmtree(BUILD_TMP)
    BUILD_TMP.mkdir(parents=True, exist_ok=True)
    DIST_DIR.mkdir(parents=True, exist_ok=True)

    try:
        assets_zip = BUILD_TMP / "assets.zip"
        build_id = build_assets_zip(assets_zip)

        app_ico = BUILD_TMP / "app.ico"
        build_app_icon(app_ico)

        cfg_path = BUILD_TMP / "app_config.txt"
        cfg_path.write_text(
            "\n".join([
                "AppName=Bidjie",
                "Subtitle=Kawaii Belalai Desktop Cursor",
                f"BuildId={build_id}",
                "Theme1Id=pink",
                "Theme1Label=Pink Kawaii",
                "Theme1Bg=255,222,232",
                "Theme1Accent=244,104,158",
                "Theme2Id=white",
                "Theme2Label=White Cream",
                "Theme2Bg=236,244,255",
                "Theme2Accent=90,165,245",
                "DefaultTheme=pink",
                "DefaultSize=48",
                "WindowBg=255,248,251",
                "CardBg=255,255,255",
                "HeaderBg=255,232,240",
                "BorderColor=242,208,224",
                "TextPrimary=56,30,42",
                "TextMuted=132,96,112",
                "PrimaryBtn=244,104,158",
                "PrimaryBtnHover=228,84,142",
            ]),
            encoding="utf-8",
        )

        out_exe = DIST_DIR / "Bidjie.exe"
        cmd = [
            str(csc),
            "/nologo",
            "/target:winexe",
            "/optimize+",
            f"/win32icon:{app_ico}",
            "/r:System.Windows.Forms.dll",
            "/r:System.Drawing.dll",
            f"/r:{comp_dll}",
            f"/r:{comp_fs_dll}",
            f"/resource:{assets_zip},assets.zip",
            f"/resource:{ROOT_DIR / 'preview.gif'},preview.gif",
            f"/resource:{cfg_path},app_config.txt",
            f"/resource:{app_ico},app.ico",
            f"/out:{out_exe}",
            str(SCRIPT_DIR / "AppLauncher.cs"),
        ]
        res = subprocess.run(cmd, capture_output=True, text=True)
        if res.returncode != 0:
            raise RuntimeError(f"csc gagal:\n{res.stdout}\n{res.stderr}")

        size_mb = out_exe.stat().st_size / (1024 * 1024)
        print(f"Built: {out_exe} ({size_mb:.2f} MB)")
    finally:
        shutil.rmtree(BUILD_TMP, ignore_errors=True)


if __name__ == "__main__":
    main()
