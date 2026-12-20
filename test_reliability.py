from pathlib import Path
import tempfile
import json
import subprocess
import os
import re

root = Path(__file__).resolve().parent
(root/'preview').mkdir(exist_ok=True)
for choice in ('NN','NY','YN','YY'):
    policy=json.loads((root/'addons'/(choice+'.json')).read_bytes())
    assert policy['policies']['DisableLaunchOnLogin'] is True, choice
print('Windows sign-in disabled for all four Frocko extension configurations')
with tempfile.TemporaryDirectory(dir=root/'preview') as tmp:
    env = dict(os.environ, TEMP=tmp, TMP=tmp)
    # Only ephemeral fixture keys. Never use the real release key in tests.
    subprocess.run(['powershell.exe','-NoProfile','-Command',"""
        $key = [Security.Cryptography.RSACng]::new(3072)
        [IO.File]::WriteAllText("$PWD\\test-key.xml",$key.ToXmlString($true))
        [IO.File]::WriteAllText("$PWD\\public.xml",$key.ToXmlString($false))
        $key.Dispose()
    """],cwd=tmp,env=env,check=True)
    compiler=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    exe=Path(tmp)/'TestReliability.exe'
    subprocess.run([compiler,'/nologo','/out:'+str(exe),'/resource:'+str(Path(tmp)/'public.xml')+',FrockoKey',
        '/r:System.Drawing.dll,System.Windows.Forms.dll,System.Security.dll,System.Web.Extensions.dll','Recovery.cs','Updates.cs',
        'Power.cs','Privacy.cs','Distribution.cs','TestReliability.cs'],cwd=root,env=env,check=True)
    subprocess.run([exe],cwd=tmp,env=env,check=True)
    # Also run the release verifier suite on a synthetic payload in this lab.
    dist=Path(tmp)/'TestDistribution.exe'
    subprocess.run([compiler,'/nologo','/out:'+str(dist),'/resource:'+str(Path(tmp)/'public.xml')+',FrockoKey',
        '/r:System.Windows.Forms.dll','Distribution.cs','TestDistribution.cs'],cwd=root,env=env,check=True)
    subprocess.run([dist,Path(tmp)/'fixture'/'Frocko-Setup-0.20.0-x64.exe'],cwd=tmp,env=env,check=True)
    subprocess.run(['powershell.exe','-NoProfile','-Command',"""
        if((Get-Content .\\test.part -Stream Zone.Identifier) -notcontains 'ZoneId=3'){throw 'Missing zone'}
    """],cwd=tmp,env=env,check=True)
page=(root/'Settings.html').read_text()
assert '.privacyrow input{' not in page and '#pick{display:block;width:100%;height:auto' in page
script=re.search('<script nonce="NONCE">(.*?)</script>',(root/'Settings.html').read_text(),re.S)[1]
subprocess.run(['node','--check'],input=script.encode(),check=True)
test="""
const crypto=require('node:crypto').webcrypto, assert=require('node:assert/strict');
const elements={}, $=id=>elements[id]??={removeAttribute(k){delete this[k]}};
let opened;const window={open(url){opened=url}};
global.fetch=()=>{throw Error("Unexpected network access")};
"""+script[script.index('let revision='):script.index("$('pick').onchange")]+"""
(async()=>{
 await fingerprint({name:'private.txt',size:3,arrayBuffer:async()=>Buffer.from('abc')});
 assert.equal(opened,undefined);$('report').onclick();
 assert.equal(opened,'https://www.virustotal.com/gui/file/ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad');
 await fingerprint({size:257*1024*1024});
 assert.equal($('report').onclick,null);
 assert.equal($('share').hidden,true);
 console.log('Local SHA-256, report URL, size limit and clearing passed');
})().catch(e=>{console.error(e);process.exitCode=1});
"""
subprocess.run(['node'],input=test.encode(),check=True)

commands=script[script.index('const commands='):script.index('function showPage()')]
fixture="""
const assert=require('node:assert/strict');
const items={}, $=id=>items[id]??={children:[],replaceChildren(){this.children=[]},append(b){this.children.push(b)},setAttribute(){},removeAttribute(){}};
const document={querySelectorAll:()=>[],createElement:()=>({setAttribute(){},scrollIntoView(){},click(){this.onclick()}}),addEventListener(){}};
let called;const tool=action=>called=action;
"""+commands+"""
$('query').value='TAB unload';
$('query').oninput();
assert.equal($('matches').children.length,1);
$('query').onkeydown({key:'Enter'});
assert.equal(called,'unloads');
$('query').value='';$('query').oninput();
$('query').onkeydown({key:'ArrowUp',preventDefault(){}});
$('query').onkeydown({key:'Enter'});
assert.equal(called,'support');
$('query').value='none found';$('query').oninput();
assert.equal($('matches').children.length,0);
console.log('Command filtering, Enter, keyboard wrap and empty state passed');
"""
subprocess.run(['node'],input=fixture.encode(),check=True)

theme=script[script.index('function decodeColors'):script.index("document.querySelectorAll('[data-pack]')")]
subprocess.run(['node','-e',theme+'''
const a=require("node:assert/strict"), pack={format:"Frocko-2",panel:"#000000",accent:"#ffffff",bits:"1010100134",theme:8};
a.equal(decodeColors(JSON.stringify(pack))[2].theme,8);
for(const x of [{hat:5},{hat:"0"},{theme:-1},{bits:"0000000099"},{panel:"url(test)"},{accent:123}])a.throws(()=>decodeColors(JSON.stringify({...pack,...x})));
a.equal(decodeColors(JSON.stringify({...pack,format:"Frocko-1"}))[2],null);
'''],check=True)
print('Theme import, legacy palette and malicious input rejection passed')

# Exercise upgrade migration without launching a browser or touching an installation.
with tempfile.TemporaryDirectory(dir=root/'preview') as tmp:
    helper=Path(tmp)/'Upgrade.exe'
    subprocess.run([compiler,'/nologo','/out:'+str(helper),'Upgrade.cs'],cwd=root,check=True)
    for enabled in (True,False):
        app=Path(tmp)/str(enabled)
        runtime=app/'runtime'
        engine=runtime/('engine-161.0.0' if enabled else 'engine-162.0.1')
        engine.mkdir(parents=True)
        (engine/'.ready').touch()
        (engine/'frocko.exe').touch()
        (app/'Frocko.exe').write_bytes(helper.read_bytes())
        (runtime/'update-old').mkdir()
        marker=runtime/'auto-install'
        if enabled:
            marker.write_text('checked')
        subprocess.run([helper,app],check=True)
        assert marker.exists()==enabled
        assert not engine.exists() and not (runtime/'update-old').exists()
print('Upgrade retains automatic update choice and skips stale downloads')

dashboard=script[script.index('function showCategories('):script.index('showCategories(EVENT_CATEGORIES)')]
subprocess.run(['node','-e',dashboard+"""
const assert=require('node:assert/strict');
let host;
const $=()=>host;
const document={createElement:()=>({style:{},setAttribute(){},append(){}})};
function render(data){
 host={rows:[],get childElementCount(){return this.rows.length},append(row){this.rows.push(row.textContent)}};
 showCategories(data);
 return host;
}
assert.match(render(null).textContent,/No breakdown/);
assert.match(render(Array(9).fill(0)).textContent,/No recorded/);
assert.deepEqual(render([0,4,0,0,0,0,0,2,3]).rows,['Tracking content · 4','Bounce tracking · 2','Other events · 3']);
console.log('Dashboard missing data, empty week and event labels passed');
"""],check=True)
