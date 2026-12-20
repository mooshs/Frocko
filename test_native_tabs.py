"""Prepare a disposable native lab. Never instrument a distribution or user profile."""
from pathlib import Path
import stage_gecko as s
s.optimized=True
s.obj=s.root/'gecko-obj-opt'
s.dist=s.obj/'dist/bin'
s.stamp=s.root/'gecko-tools/build-opt.ok'
s.dest=s.app/'preview/desk016b'
if s.dest.resolve()!=s.dest: raise ValueError(s.dest)
version=s.validate()
s.stage(version)
(s.dest/'runtime/appearance.txt').write_text('0|1|1|Frocko|0|1|11100|000000002b2a339ce582|0|11')
init=s.dest/f'runtime/engine-{version}/browser/chrome/browser/content/browser/browser-init.js'
script=init.read_text(encoding='utf8')
assert script.count('const timer = window.setInterval(sweep,60000);')==1
script=script.replace('const timer = window.setInterval(sweep,60000);','''
    const timer = 0;
    const report = msg => IOUtils.writeUTF8(PathUtils.join(PathUtils.profileDir,"frocko-result.txt"),msg);
    window.setTimeout(async () => {
      try {
        const wait = ms => new Promise(resolve=>window.setTimeout(resolve,ms));
        const active = gBrowser.selectedTab;
        const url = active.linkedBrowser.currentURI.spec;
        if (!url.startsWith("http://127.0.0.1:")) throw Error("Expected local welcome");
        const open = () => gBrowser.addTab(url,{triggeringPrincipal:Services.scriptSecurityManager.getSystemPrincipal(),inBackground:true});
        const pin = open(), target = open();
        gBrowser.pinTab(pin);
        await wait(4000);
        if (!review(gBrowser.tabs,Date.now()).some(r=>r.tab===target)) throw Error("duplicate");
        for(let i=0;i<gBrowser.tabs.length && !target.hasAttribute('pending');i++) await sweep();
        await wait(1000);
        if (!target.hasAttribute("pending") || pin.hasAttribute("pending") || active.hasAttribute("pending")) throw Error("sleep "+target.lastAccessed+" "+safe(target));
        gBrowser.selectedTab=target;
        await wait(2500);
        if (target.hasAttribute("pending") || target.linkedBrowser.currentURI.spec!==url) throw Error("wake");
        gBrowser.removeTab(pin);
        await report("PASS duplicate review, sleep, pinned and selected protection, wake");
      } catch(err) { await report(String(err)); }
    },8000);
''').replace('eligible(tab,Date.now(),delay)','eligible(tab,Date.now(),0)')
script=script.replace('    const key="frocko.workspace"', '    const key="frocko.workspace"')
script=script.replace('    function open(){panel.hidden', '''    window.setTimeout(async()=>{
      const log=msg=>IOUtils.writeUTF8(PathUtils.join(PathUtils.profileDir,"desk-result.txt"),msg);
      try {
        open();
        if(!list.querySelector("button"))throw Error("commands");
        input.value="screenshot"; render();
        if(list.querySelectorAll("button").length!==1)throw Error("search");
        input.value="";
        write("notes",[{id:"test",text:"frog ✓"}]);
        if(read("notes")[0].text!=="frog ✓")throw Error("note");
        write("sessions",[{date:Date.now(),urls:["https://example.org/"]}]);
        timeline();
        if(list.childElementCount<3)throw Error("timeline");
        const t=gBrowser.selectedTab;
        activate("Study");
        if(!t.hidden||group(gBrowser.selectedTab)!=="Study")throw Error("switch");
        activate("Main");
        if(t.hidden)throw Error("reveal");
        showAll();
        for(const id of ["Browser:Screenshot","Browser:ShowAllHistory","Browser:ShowAllBookmarks","Tools:Downloads"])
          if(!document.getElementById(id)?.doCommand)throw Error(id);
        await log("PASS desk, search, note, timeline, workspaces, commands");
      }catch(err){await log(String(err));}
    },23000);
    function open(){panel.hidden''')
script=script.replace('  });\n})();','  }).catch(e=>IOUtils.writeUTF8(PathUtils.join(PathUtils.profileDir,"error-result.txt"),String(e)+e.stack));\n})();')
init.write_bytes(script.encode())
