"""Optional English to Simplified Chinese CPU translator for Windows x64."""
from pathlib import Path
import hashlib, os, shutil, subprocess, sys, tempfile, urllib.request, zipfile

root = Path(__file__).resolve().parent
os.chdir(root)
if sys.platform != "win32" or sys.version_info[:2] != (3, 14) or sys.maxsize < 2**32:
    sys.exit("Run with 64-bit CPython 3.14 on Windows.")
subprocess.run([sys.executable, "-m", "venv", "runtime"], check=True)
subprocess.run([str(root/"runtime/Scripts/python.exe"), "-m", "pip", "install",
                "--only-binary=:all:", "ctranslate2==4.9.5", "sentencepiece==0.2.3",
                "numpy==2.6.0", "pyyaml==6.0.5"], check=True)
target = root / "translate-en_zh-1_9"
if target.exists():
    sys.exit("Existing model directory kept. Run --test to verify.")
with tempfile.TemporaryDirectory(dir=root) as folder:
    archive = Path(folder)/"model.zip"
    if len(sys.argv) == 2:
        archive = Path(sys.argv[1])
    else:
        subprocess.run([str(Path(os.environ["SystemRoot"])/"System32/curl.exe"),
                        "-fsSL", "--retry", "2",
                        "https://argos-net.com/v1/translate-en_zh-1_9.argosmodel",
                        "-o", str(archive)], check=True)
    with archive.open("rb") as f:
        digest = hashlib.file_digest(f, "sha256").hexdigest()
    if digest != "433e7c4f034d87fbe2353161e05f18646d7999452f801a4e1f0378522b9850ab":
        sys.exit("Unexpected model checksum. Installation stopped.")
    with zipfile.ZipFile(archive) as z:
        for name in ["README.md","sentencepiece.model","model/model.bin","model/config.json","model/shared_vocabulary.json"]:
            z.extract(target.name+"/"+name, folder)
    shutil.move(str(Path(folder)/target.name),str(target))
print("Restart LinguaLayer to use local translation.")
