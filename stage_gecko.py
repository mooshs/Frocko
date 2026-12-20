"""Stage a completed local Windows Gecko build into a fresh Frocko development copy."""
from pathlib import Path
import json
import hashlib
import re
import shutil
import sys

app = Path(__file__).resolve().parent
root = app.parent
optimized = __name__ == '__main__' and '--optimized' in sys.argv[1:]
obj = root / ('gecko-obj-opt' if optimized else 'gecko-obj')
stamp = root/'gecko-tools'/('build-opt.ok' if optimized else 'build.ok')
dist = obj / 'dist/bin'
dest = root / ('Frocko-0.18.0-opt' if optimized else 'Frocko-0.18.0-dev')
assets = ['New-MozillaEdition.ps1', 'Frocko.exe', 'frog.ico', 'Choose Extensions.bat', 'Recover Frocko.bat',
          'user.js', 'Settings.html', 'Soundboard.html', 'Welcome.html',
          'chrome/frog.svg', 'chrome/Moonlit-Pond.svg', 'chrome/userContent.css',
          'chrome/userChrome.css', *['addons/'+s+'.json' for s in ('NN','NY','YN','YY')]]


def validate():
    config = (obj/'config.status').read_text(encoding='utf-8')
    if optimized and "'MOZ_OPTIMIZE': '1'" not in config:
        raise ValueError('Optimization disabled')
    for name, value in {'MOZ_APP_NAME':'frocko', 'MOZ_APP_VENDOR':'Frocko',
                        'MOZ_APP_REMOTINGNAME':'frocko','MOZ_APP_BASENAME':'Frocko',
                        'MOZ_BRANDING_DIRECTORY':'browser/branding/frocko',
                        'MOZ_SANDBOX':'1','MOZ_REQUIRE_SIGNING':'1',
                        'MOZ_UPDATE_CHANNEL':'frocko'}.items():
        if f"'{name}': '{value}'" not in config:
            raise ValueError(name)
    version = re.search(r"'MOZ_APP_VERSION': '([0-9.]+)'",config)[1]
    if not (obj/'build/application.ini').is_file():
        raise RuntimeError('The native build has not generated its application metadata yet')
    ini=(obj/'build/application.ini').read_text(encoding='utf-8')
    for field in ('Name=Frocko','Vendor=Frocko','RemotingName=frocko','Version='+version):
        if field not in ini.splitlines():
            raise ValueError(field)
    branding=dist/'browser/chrome/browser/content/branding'
    if (branding/'about-logo.svg').read_bytes()!=(app/'chrome/frog.svg').read_bytes():
        raise ValueError('Incorrect application logo')
    if '-brand-full-name = Frocko' not in (dist/'browser/localization/en-US/branding/brand.ftl').read_text():
        raise ValueError('Incorrect full brand')
    for item in assets:
        path = app/item
        if path.resolve()!=path or not path.is_file():
            raise ValueError(path)
        if item.endswith('.json') and json.loads(path.read_bytes())['policies'].get('DisableLaunchOnLogin') is not True:
            raise ValueError('Startup protection missing')
    return version


def stage(version):
    if not stamp.is_file():
        raise RuntimeError('Complete Build-Gecko.ps1 build before staging')
    for name in ['frocko.exe','xul.dll','mozglue.dll','browser/chrome']:
        if not (dist/name).exists():
            raise FileNotFoundError(name)
    binary=dist/'frocko.exe'
    digest=hashlib.sha256(binary.read_bytes()).hexdigest()
    if digest!=stamp.read_text().strip().lower():
        raise RuntimeError('Incomplete or changed native build')
    if (dist/'firefox.exe').exists() or (dist/'distribution/policies.json').exists():
        raise ValueError('Unexpected build contents')
    dest.mkdir()
    engine=dest/'runtime'/('engine-'+version)
    def copy_file(src,target):
        path=Path(src).resolve(strict=True)
        if not any(path.is_relative_to(root/base) for base in ('gecko-src',obj.name,'gecko-tools')):
            raise ValueError(path)
        return shutil.copy2(path,target)
    def exclude_links(folder,names):
        for name in names:
            path=Path(folder)/name
            if path.is_dir() and not path.resolve().is_relative_to(root):
                raise ValueError(path)
        return []
    shutil.copytree(dist,engine,copy_function=copy_file,ignore=exclude_links)
    init=engine/'browser/chrome/browser/content/browser/browser-init.js'
    overlay=app/'frocko-tabs.js'
    if init.resolve()!=init or overlay.resolve()!=overlay or b'var delayedStartupPromise' not in init.read_bytes():
        raise ValueError('Unexpected native startup script')
    with init.open('ab') as js:
        desk=app/'frocko-desk.js'
        if desk.resolve()!=desk: raise ValueError(desk)
        js.write(b'\n'+overlay.read_bytes()+b'\n'+desk.read_bytes())
    for item in assets:
        (dest/item).parent.mkdir(exist_ok=True,parents=True)
        shutil.copyfile(app/item,dest/item)
    (engine/'distribution').mkdir(exist_ok=True)
    (engine/'distribution/policies.json').write_text('{"policies":{"DisableLaunchOnLogin":true}}')
    (engine/'.ready').write_text('frocko-native')
    print('Staged',dest)


if __name__=='__main__':
    if optimized: sys.argv.remove('--optimized')
    lab = sys.argv[1:]==['--benchmark']
    if lab:
        dest=app/'preview'/('saver016' if optimized else 'baseline016')
        if dest.resolve()!=dest:
            raise ValueError('Unexpected benchmark path')
    v=validate()
    if sys.argv[1:]==['--check']:
        print('Frocko identity, sandbox, signing and launch policy configured for',v)
    elif lab or sys.argv[1:]==[]:
        stage(v)
        if lab and optimized:
            (dest/'runtime/appearance.txt').write_text('0|1|1|Frocko|0|1|11100|000000002b2a339ce582|1')
    else:
        raise SystemExit('Usage: stage_gecko.py [--optimized] [--check | --benchmark]')
