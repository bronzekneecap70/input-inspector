"""Downloads the fonts at build time (they are not stored in the repository).

Special Elite by Astigmatic (program text, Apache License 2.0) and VT323 by Peter Hull (Ohms' speech bubble,
SIL Open Font License 1.1), from the Google Fonts repository. The files are pinned to one commit and checked with
SHA-256, so the build always gets exactly these bytes. The license texts are built into the program.
"""
import hashlib
import os
import urllib.request

COMMIT = "5026800714d07231937d92eb4cceabf06e05d74e"
BASE = f"https://raw.githubusercontent.com/google/fonts/{COMMIT}/"
# local name -> (path in the Google Fonts repository, SHA-256)
FILES = {
    "SpecialElite-Regular.ttf": ("apache/specialelite/SpecialElite-Regular.ttf", "a776fcb4ceb8bdf03e2967688ebdad42680de5b91a7e62c17e718ae212d14bc4"),
    "SpecialElite-LICENSE.txt": ("apache/specialelite/LICENSE.txt", "cfc7749b96f63bd31c3c42b5c471bf756814053e847c10f3eb003417bc523d30"),
    "VT323-Regular.ttf": ("ofl/vt323/VT323-Regular.ttf", "cf4de751ada78ceac033dbe16a687742939995b77bc2a052ae17a4957958594d"),
    "VT323-OFL.txt": ("ofl/vt323/OFL.txt", "27d9af34210253e7ca1251fbace86c6f65b40031d6ce1a75493a1b2093631298"),
}
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "fonts")


def _sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def fetch() -> None:
    os.makedirs(OUT, exist_ok=True)
    for name, (remote, expected) in FILES.items():
        path = os.path.join(OUT, name)
        if os.path.exists(path):
            with open(path, "rb") as f:
                if _sha256(f.read()) == expected:
                    continue
        with urllib.request.urlopen(BASE + remote, timeout=60) as response:
            data = response.read()
        if _sha256(data) != expected:
            raise SystemExit(f"{name}: checksum does not match. Build stopped.")
        with open(path, "wb") as f:
            f.write(data)


if __name__ == "__main__":
    fetch()
