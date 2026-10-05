"""Shared paths and safe filesystem helpers for this project only."""
from pathlib import Path
import configparser, hashlib, json, os, subprocess

ROOT = Path(__file__).resolve().parents[1]
CONFIG = json.loads((ROOT / 'config/build.json').read_text(encoding='utf-8'))
SOURCE = ROOT / CONFIG['skin_source']
BUILD = ROOT / CONFIG['build_directory']
SETTINGS = Path(os.environ['APPDATA']) / 'Rainmeter/Rainmeter.ini'
RAINMETER = Path(os.environ.get('ProgramFiles', r'C:\Program Files')) / 'Rainmeter/Rainmeter.exe'
NO_WINDOW = subprocess.CREATE_NO_WINDOW


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def run(args, **kwargs):
    return subprocess.run([str(a) for a in args], check=True, timeout=kwargs.pop('timeout', 45), creationflags=NO_WINDOW, **kwargs)


def read_ini(path):
    data = Path(path).read_bytes()
    encoding = 'utf-16' if data.startswith((b'\xff\xfe', b'\xfe\xff')) else 'utf-8-sig'
    parser = configparser.ConfigParser(interpolation=None, strict=False)
    parser.optionxform = str
    parser.read_string(data.decode(encoding))
    return parser


def runtime_skin():
    cfg = read_ini(SETTINGS)
    return Path(cfg.get('Rainmeter', 'SkinPath')) / 'StardewUI'


def resource_manifest():
    return json.loads((ROOT / 'config/runtime-assets.json').read_text(encoding='utf-8'))


def write_json(path, value):
    Path(path).parent.mkdir(parents=True, exist_ok=True)
    Path(path).write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding='utf-8')


def bang(*args):
    run([RAINMETER, *args], timeout=15)

# Stable names used by maintained Rainmeter integration probes.
STATE = ROOT / "config/deployment.json"
EXE = RAINMETER
MODULES = ("Clock", "Hotbar", "Vitals", "Calendar", "Agenda")
read_config = read_ini
