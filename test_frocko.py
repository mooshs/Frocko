"""Run with the project virtual environment on Windows. No personal profile needed."""
from pathlib import Path
import os
import shutil
import sqlite3
import subprocess
import tempfile

root = Path(__file__).resolve().parent
preview = root / 'preview'
preview.mkdir(exist_ok=True)
compiler = Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
with tempfile.TemporaryDirectory(dir=preview) as tmp:
    lab = Path(tmp)
    shutil.copytree(root/'chrome', lab/'chrome')
    shutil.copyfile(root/'Settings.html', lab/'Settings.html')
    shutil.copyfile(root/'user.js',lab/'user.js')
    profile = lab/'runtime/test'
    profile.mkdir(parents=True)
    db = sqlite3.connect(profile/'protections.sqlite')
    try:
        db.executescript("""CREATE TABLE events(count INTEGER,timestamp DATE,type INTEGER);
            INSERT INTO events VALUES (1,date('now','-6 days'),0),(2,date('now'),7),
                (3,date('now'),42),(99,date('now','-7 days'),1);""")
    finally:
        db.close()
    exe = lab/'TestAppearance.exe'
    env = dict(os.environ, TMP=tmp, TEMP=tmp)
    subprocess.run([compiler,'/nologo','/out:'+str(exe),'/r:System.Web.Extensions.dll',
                    'Appearance.cs','Customize.cs','SoundPack.cs','Privacy.cs','TestAppearance.cs'],env=env,cwd=root,check=True)
    subprocess.run([exe], cwd=lab, env=env, check=True)
