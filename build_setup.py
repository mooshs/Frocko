"""Package reviewed local files only. Run from the Frocko project directory."""
from pathlib import Path
import hashlib
import subprocess
import sys

out = Path('../review-0.13.0/final').resolve()
out.mkdir(parents=True, exist_ok=True)
compiler = Path(sys.argv[1]).resolve()
engine = Path('runtime/engine-162.0.1')
files = list(map(Path, ['Frocko.exe', 'frog.ico', 'Choose Extensions.bat', 'Recover Frocko.bat',
    'user.js', 'Settings.html', 'Soundboard.html', 'Welcome.html',
    'chrome/frog.svg', 'chrome/Moonlit-Pond.svg', 'chrome/userContent.css',
    'chrome/userChrome.css', *['addons/'+s+'.json' for s in ('NN','NY','YN','YY')]]))
for line in Path('engine.sha256').read_text().splitlines():
    digest, rel = line.split(' ', 1)
    path = engine / rel
    if hashlib.sha256(path.read_bytes()).hexdigest().upper() != digest:
        raise ValueError(path)
    files.append(path)
install, remove, dirs = [], [], set()
for path in files:
    if path.resolve() != Path.cwd()/path or path.is_absolute() or '..' in path.parts or '$' in str(path):
        raise ValueError(path)
    dirs.update(path.parents)
    install.extend([f'SetOutPath "$INSTDIR\\{path.parent}"', f'File "{path}"'])
    remove.append(f'Delete "$INSTDIR\\{path}"')
remove.extend(f'RMDir "$INSTDIR\\{d}"' for d in sorted(dirs,key=lambda d:-len(d.parts)) if d.parts)
for lab in ((True,) if '--lab-only' in sys.argv[2:] else (True,False)):
    dest = out / ('lab.exe' if lab else 'Frocko-Setup-0.13.0-x64.exe')
    if dest.exists():
        raise FileExistsError(dest)
    script = (Path('setup.nsi').read_text().replace('@OUTPUT@',str(dest))
              .replace('@LAB@',str(out/'lab')).replace('@FILES@','\n'.join(install))
              .replace('@REMOVE@','\n'.join(remove)))
    subprocess.run([compiler,'/V2', *(['/DLAB'] if lab else []), '-'],
                   input=script.encode('ascii'),check=True)
    print(dest, flush=True)
