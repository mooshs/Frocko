"""Package reviewed local files only. Run from the Frocko project directory."""
from pathlib import Path
import hashlib
import subprocess
import sys

out = Path('../review-0.17.0/final').resolve()
out.mkdir(parents=True, exist_ok=True)
compiler = Path(sys.argv[1]).resolve()
import stage_gecko as native

native.obj=native.root/'gecko-obj-opt'
native.dist=native.obj/'dist/bin'
native.optimized=True
native.stamp=native.root/'gecko-tools/build-opt.ok'
native.dest=out/'payload'
if out != native.root/'review-0.17.0/final':
    raise ValueError(out)
version=native.validate()
if version!='162.0.1':
    raise ValueError(version)
native.stage(version)
files=sorted(p.relative_to(native.dest) for p in native.dest.rglob('*') if p.is_file())
with (out/'payload.sha256').open('x',encoding='utf8') as manifest:
    for rel in files:
        source=native.dest/rel
        if source.resolve()!=source or any(c in str(rel) for c in '$"'):
            raise ValueError(rel)
        manifest.write(hashlib.sha256(source.read_bytes()).hexdigest()+'  '+str(rel)+'\n')
install, remove, dirs = [], [], set()
for path in files:
    if path.is_absolute() or '..' in path.parts or '$' in str(path):
        raise ValueError(path)
    dirs.update(path.parents)
    install.extend([f'SetOutPath "$INSTDIR\\{path.parent}"', f'File "{path}"'])
    remove.append(f'Delete "$INSTDIR\\{path}"')
remove.extend(f'RMDir "$INSTDIR\\{d}"' for d in sorted(dirs,key=lambda d:-len(d.parts)) if d.parts)
import os
helper=out/'Upgrade.exe'
subprocess.run([Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe','/nologo','/target:winexe','/out:'+str(helper),'Upgrade.cs'],check=True)
for lab in ((True,) if '--lab-only' in sys.argv[2:] else (True,False)):
    dest = out / ('lab.exe' if lab else 'Frocko-Setup-0.17.0-x64.exe')
    if dest.exists():
        raise FileExistsError(dest)
    script = (Path('setup.nsi').read_text().replace('@OUTPUT@',str(dest)).replace('@HELPER@',str(helper))
              .replace('@LAB@',str(out/'lab')).replace('@FILES@','\n'.join(install))
              .replace('@REMOVE@','\n'.join(remove)))
    subprocess.run([compiler,'/V2', *(['/DLAB'] if lab else []), '-'],
                   cwd=native.dest,input=script.encode('ascii'),check=True)
    print(dest, flush=True)
