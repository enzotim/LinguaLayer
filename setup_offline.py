"""Install optional local translation packs. Run py -3.14 setup_offline.py ja ko"""
import argparse, re
import hashlib
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import zipfile

# (archive version, internal directory, SHA-256)
PACKS = {
    "zh": ("1_9", "translate-en_zh-1_9", "433e7c4f034d87fbe2353161e05f18646d7999452f801a4e1f0378522b9850ab"),
    "ja": ("1_1", "en_ja", "16300cc4eaa85320520cabcf433b63d01be40ef6966251de72043a083408f716"),
    "ko": ("1_1", "en_ko", "e03d8e65e6d44525ec5808c3409fcf8728c76c2c76925372b6d3dc3278de17fc"),
}
for spec in Path(__file__).with_name("models.txt").read_text("ascii").split():
    code,version=spec.split(":")
    if not re.fullmatch("[a-z]{2}",code) or not re.fullmatch("[0-9_]+",version):
        raise ValueError(spec)
    PACKS.setdefault(code,(version,None,None))
PACKS["de"] = (PACKS["de"][0],None,"6cd847f0c06c9c66013e6b0932e07fd54a6d90894659c02bf6c5247b72fb25b1")
PACKS["es"] = (PACKS["es"][0],None,"d698d0ef87ad70d5d184b7fa6965905bf4368f09a2bb9ffb165a79bac96af0c4")
PACKS["fr"] = (PACKS["fr"][0],None,"3a65ed83364f4e7b06e30f9dd823db1934899ed3ce839e63f46dc7b09dc797b4")
PACKS["ar"] = (PACKS["ar"][0],None,"e2a6e84337f7ebbb55f9dc61dcba3a861c0d786ae5a46fa198fd8d6473f5c775")
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("targets", nargs="*", help="model codes in models.txt (default zh)")
parser.add_argument("--archive", type=Path, help="Use a previously downloaded package for one language")
args = parser.parse_args()
langs = args.targets or ["zh"]
if len(langs)==1 and langs[0] not in PACKS and Path(langs[0]).is_file():
    args.archive, langs = Path(langs[0]), ["zh"]
if any(lang not in PACKS for lang in langs) or (args.archive and len(langs)!=1):
    parser.error("See models.txt for valid codes. --archive requires exactly one language.")
if sys.platform != "win32" or sys.version_info[:2] != (3, 14) or sys.maxsize < 2**32:
    sys.exit("Run with 64-bit CPython 3.14 on Windows.")
root = Path(__file__).resolve().parent
python = root/"runtime/Scripts/python.exe"
if (python.parent/"python314._pth").is_file():
    # The installer embeds Python only. Fetch pinned binary packages on first use.
    deps = python.parent/"Lib/site-packages"
    if not deps.exists():
        with tempfile.TemporaryDirectory(dir=python.parent) as tmp:
            dest=Path(tmp)/"deps"
            for line in (root/"wheels.txt").read_text("ascii").splitlines():
                url,expected=line.split()
                if not url.startswith("https://files.pythonhosted.org/packages/"):
                    sys.exit("Unexpected package host")
                print("Downloading",url.rsplit("/",1)[-1],flush=True)
                archive=Path(tmp)/"wheel.zip"
                subprocess.run([str(Path(os.environ["SystemRoot"])/"System32/curl.exe"),
                                "-fsSL","--retry","2","--max-time","240",url,"-o",str(archive)],check=True)
                with archive.open("rb") as f:
                    if hashlib.file_digest(f,"sha256").hexdigest()!=expected:
                        sys.exit("Package checksum mismatch")
                with zipfile.ZipFile(archive) as z:
                    z.extractall(dest)
            deps.parent.mkdir(exist_ok=True)
            dest.rename(deps)
else:
    if not python.exists():
        subprocess.run([sys.executable, "-m", "venv", str(root/"runtime")], check=True)
    subprocess.run([str(python), "-m", "pip", "install", "--only-binary=:all:",
                    "ctranslate2==4.9.5", "sentencepiece==0.2.3", "numpy==2.6.0", "pyyaml==6.0.5"], check=True)
for lang in langs:
    version, folder, sha = PACKS[lang]
    target = root/f"translate-en_{lang}-{version}"
    if target.exists():
        print("Keeping",target.name)
        continue
    with tempfile.TemporaryDirectory(dir=root) as tmp:
        archive = args.archive or Path(tmp)/"model.zip"
        if not args.archive:
            subprocess.run([str(Path(os.environ["SystemRoot"])/"System32/curl.exe"), "-fsSL",
                            "--retry","2", f"https://argos-net.com/v1/{target.name}.argosmodel",
                            "-o",str(archive)],check=True)
        with archive.open("rb") as f:
            digest=hashlib.file_digest(f,"sha256").hexdigest()
        if sha and digest!=sha:
            sys.exit(f"Invalid {lang} archive. Checksum mismatch.")
        print("SHA-256",digest)
        with zipfile.ZipFile(archive) as z:
            roots=[n[:-len("model/model.bin")] for n in z.namelist() if n.endswith("/model/model.bin")]
            if len(roots)!=1:
                sys.exit("Unsupported package layout")
            prefix=roots[0]
            safe=Path(tmp)/"pack"
            allowed=["README.md","metadata.json","sentencepiece.model","model/model.bin",
                     "model/config.json","model/shared_vocabulary.json","model/shared_vocabulary.txt",
                     "model/source_vocabulary.json","model/target_vocabulary.json",
                     "model/source_vocabulary.txt","model/target_vocabulary.txt"]
            for name in allowed:
                if prefix+name not in z.namelist():
                    continue
                out=safe/name
                out.parent.mkdir(parents=True,exist_ok=True)
                with z.open(prefix+name) as src, out.open("wb") as dest:
                    shutil.copyfileobj(src,dest)
            if not (safe/"sentencepiece.model").is_file():
                sys.exit("Unsupported tokenizer for "+lang)
        subprocess.run([str(python),"-I","-c",
                        "import ctranslate2 as c,sentencepiece as s,sys; s.SentencePieceProcessor(model_file=sys.argv[1]); c.Translator(sys.argv[2],device='cpu')",
                        str(safe/"sentencepiece.model"),str(safe/"model")],check=True)
        shutil.move(str(safe),str(target))
        print("Installed",target.name)
print("Restart LinguaLayer and choose your language from the tray menu.")
