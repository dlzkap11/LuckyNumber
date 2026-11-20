"""Builds Assets/Art/Fonts/Galmuri11.ttf, the Korean pixel font, as a subset of Galmuri11.

The full font (https://github.com/quiple/galmuri, SIL OFL 1.1) is 5 MB, mostly Hanja and kana the game never
shows. The subset keeps printable ASCII and Latin-1, common punctuation, the 2,350 Hangul syllables of
KS X 1001 (practically all modern Korean text) and every other character the game's scripts use, so a
translation with a rarer syllable still renders. Re-run it after adding Korean text.

    pip install fonttools
    python Tools/Fonts/subset_galmuri.py path/to/Galmuri11.ttf
"""
import pathlib
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets" / "Art" / "Fonts" / "Galmuri11.ttf"

RANGES = [
    (0x0020, 0x007E),  # ASCII
    (0x00A0, 0x00FF),  # Latin-1
    (0x2010, 0x2027),  # dashes, quotes, ellipsis
    (0x2190, 0x2193),  # arrows
    (0x3131, 0x318E),  # Hangul compatibility jamo
]


def ks_x_1001_hangul():
    """The 2,350 precomposed syllables of KS X 1001 (EUC-KR rows 0xB0-0xC8)."""
    chars = []
    for lead in range(0xB0, 0xC9):
        for trail in range(0xA1, 0xFF):
            try:
                chars.append(bytes([lead, trail]).decode("euc-kr"))
            except UnicodeDecodeError:
                pass
    return chars


def used_characters():
    """Every non-ASCII character in the game's scripts (the translations live in Strings.Ko.cs)."""
    chars = set()
    for path in (ROOT / "Assets" / "Scripts").rglob("*.cs"):
        chars.update(c for c in path.read_text(encoding="utf-8") if ord(c) > 0x7E)
    return chars


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    codepoints = set()
    for lo, hi in RANGES:
        codepoints.update(range(lo, hi + 1))
    codepoints.update(ord(c) for c in ks_x_1001_hangul())
    codepoints.update(ord(c) for c in used_characters())
    unicodes = ",".join(f"U+{cp:04X}" for cp in sorted(codepoints))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(
        [sys.executable, "-m", "fontTools.subset", sys.argv[1], f"--unicodes={unicodes}",
         "--layout-features=*", "--name-IDs=*", "--name-legacy", "--notdef-outline", f"--output-file={OUT}"],
        check=True,
    )
    print(f"{OUT.relative_to(ROOT)}: {len(codepoints)} code points, {OUT.stat().st_size // 1024} KB")


if __name__ == "__main__":
    main()
