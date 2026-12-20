import os
from pathlib import Path
import subprocess
import tempfile

Path('preview').mkdir(exist_ok=True)
with tempfile.TemporaryDirectory(dir='preview') as tmp:
    exe = Path(tmp)/'TestDistribution.exe'
    compiler = Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    subprocess.run([compiler, '/nologo', '/out:'+str(exe), '/r:System.Windows.Forms.dll',
                    '/resource:Frocko.public.xml,FrockoKey', 'Distribution.cs','TestDistribution.cs'], check=True)
    subprocess.run([exe, '../review-0.16.0/final/Frocko-Setup-0.16.0-x64.exe'],check=True)
