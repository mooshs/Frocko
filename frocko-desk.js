// Native Frocko browser chrome. No content-page messaging or remote scripts.
;(() => {
  function safeLink(spec) {
    try {
      const u = new URL(spec);
      return /^https?:$/.test(u.protocol) && !u.username && !u.password &&
        !["localhost","127.0.0.1","[::1]"].includes(u.hostname) && u.href.length <= 2048 ? u : null;
    } catch { return null; }
  }
  function engineForm(name,template){
    name=name.trim();template=template.trim();
    const url=safeLink(template);
    if(!name || name.length>64 || !url || url.protocol!=="https:" || url.hash ||
       template.split("%s").length!==2 || /[{}\x00-\x20]/.test(template) ||
       !(url.pathname+url.search).includes("%s"))throw Error("Use an HTTPS search URL with one %s in the path or query.");
    return {name,url:template.replace("%s","{searchTerms}"),alias:"",method:"GET"};
  }
  function processLabel(p){
    return p ? "PID "+p.pid+" · "+Math.round(p.memory/1048576)+" MiB · "+(p.cpuTime/1e9).toFixed(1)+" s CPU" : "No active process";
  }
  if (typeof window === "undefined") { module.exports={safeLink,engineForm,processLabel}; return; }
  delayedStartupPromise.then(() => {
    if (PrivateBrowsingUtils.isWindowPrivate(window)) return;
    const {SessionStore:store}=ChromeUtils.importESModule("moz-src:///browser/components/sessionstore/SessionStore.sys.mjs");
    const html=tag=>document.createElementNS("http://www.w3.org/1999/xhtml",tag);
    const panel=html("div");
    panel.id="frocko-desk";
    panel.hidden=true;
    panel.style.cssText="width:270px;min-width:220px;overflow:auto;background:var(--fg-panel,#272833);color:var(--fg-text,#eee);padding:14px;font:14px system-ui;box-sizing:border-box";
    document.getElementById("tabbrowser-tabbox").before(panel);
    const launcher=document.createXULElement("toolbarbutton");
    launcher.id="frocko-desk-button";
    launcher.setAttribute("label","Desk");
    launcher.setAttribute("tooltiptext","Frocko Desk · Ctrl+K");
    launcher.style.cssText="order:-9;padding:4px 8px;color:var(--fg-text)";
    document.getElementById("PanelUI-button").after(launcher);
    const input=html("input"), list=html("div"), status=html("p");
    input.type="search"; input.placeholder="Find a command  ·  Ctrl+K";
    input.style.cssText="box-sizing:border-box;width:100%;padding:9px;border:1px solid currentColor;border-radius:9px;background:var(--fg-field,#111);color:inherit";
    status.setAttribute("role","status");
    panel.append(input,status,list);
    const key="frocko.workspace", fallback="Main";
    const group=t=>store.getCustomTabValue(t,key)||fallback;
    const tabs=()=>[...gBrowser.tabs].filter(t=>!t.closing);
    const ownHidden=t=>store.getCustomTabValue(t,"frocko.hidden")==="1";
    let current=group(gBrowser.selectedTab), switching=false;
    function reveal(t){
      if(ownHidden(t)){gBrowser.showTab(t);store.deleteCustomTabValue(t,"frocko.hidden");}
    }
    function activate(name,move=false){
      if(!name.trim() || name.length>36 || /[\x00-\x1f]/.test(name))return;
      switching=true;
      try {
        const source=gBrowser.selectedTab;
        if(move && !source.pinned)store.setCustomTabValue(source,key,name);
        current=name;
        for(const t of tabs())if(group(t)===name||t.pinned)reveal(t);
        let target=tabs().find(t=>group(t)===name && !t.hidden && !t.pinned);
        if(!target)target=gBrowser.addTrustedTab("about:newtab");
        gBrowser.selectedTab=move&&!source.pinned?source:target;
        for(const t of tabs()){
          if(t.pinned||t.hidden||t.selected||(t.splitview || t.splitView)||t.group||group(t)===name)continue;
          gBrowser.hideTab(t,"frocko");
          if(t.hidden)store.setCustomTabValue(t,"frocko.hidden","1");
        }
      } finally {switching=false;}
      render();
    }
    function showAll(){
      for(const t of tabs())reveal(t);
      current=group(gBrowser.selectedTab);render();
    }
    function read(name){
      const data=Services.prefs.getStringPref("frocko.desk."+name,"");
      return data?JSON.parse(decodeURIComponent(ring().decryptString(data))):[];
    }
    function ring(){return Cc["@mozilla.org/security/sdr;1"].getService(Ci.nsISecretDecoderRing);}
    function write(name,data){
      const encoded=encodeURIComponent(JSON.stringify(data));
      if(encoded.length>180000)throw Error("Storage full. Remove older entries.");
      Services.prefs.setStringPref("frocko.desk."+name,ring().encryptString(encoded));
    }
    // Use the site's own dark palette. Reset our override on cross-origin navigation.
    const managed=new WeakSet();
    let darkSites=new Set();
    function schemeKey(browser,spec){
      const url=safeLink(spec);
      return url && (browser.getAttribute("usercontextid")||"0")+"|"+url.origin;
    }
    function applyScheme(browser,spec){
      const context=browser.browsingContext;
      if(!context)return;
      const key=schemeKey(browser,spec);
      const dark=key && darkSites.has(key);
      if(dark){
        context.prefersColorSchemeOverride="dark";
        managed.add(browser);
      }else if(managed.delete(browser)){
        context.prefersColorSchemeOverride="none";
      }
    }
    function refreshSchemes(){
      try{darkSites=new Set(read("darkOrigins"));}catch{darkSites.clear();}
      for(const tab of tabs()){
        const b=tab.linkedBrowser;
        if(!tab.hasAttribute("pending"))applyScheme(b,b.currentURI.spec);
      }
    }
    const watcher={onLocationChange(browser,progress,request,location){
      if(progress?.isTopLevel)applyScheme(browser,location.spec);
    }};
    gBrowser.addTabsProgressListener(watcher);
    Services.prefs.addObserver("frocko.desk.darkOrigins",refreshSchemes);
    window.addEventListener("unload",()=>{
      Services.prefs.removeObserver("frocko.desk.darkOrigins",refreshSchemes);
      gBrowser.removeTabsProgressListener(watcher);
    },{once:true});
    refreshSchemes();
    function toggleDark(){
      const b=gBrowser.selectedBrowser,key=schemeKey(b,b.currentURI.spec);
      if(!key)throw Error("Open a website first.");
      const sites=read("darkOrigins"),off=sites.includes(key);
      write("darkOrigins",off?sites.filter(s=>s!==key):[...sites,key]);
      status.textContent=off?"Site follows browser colors.":"Dark palette requested for this site and container.";
    }
    function note(){
      const tab=gBrowser.selectedTab,url=safeLink(tab.linkedBrowser.currentURI.spec);
      if(!url)throw Error("Open a website to use notes.");
      const id=tab.userContextId+"|"+url.origin;
      const notes=read("notes"),item=notes.find(n=>n.id===id);
      const value={value:item?.text||""};
      if(!Services.prompt.prompt(window,"Site note",url.origin+" · Clear to delete",value,null,{}))return;
      if(value.value.length>4000)throw Error("Limit notes to 4,000 characters.");
      const next=notes.filter(n=>n.id!==id);
      if(value.value.trim())next.push({id,text:value.value});
      write("notes",next);
      status.textContent=value.value.trim()?"Note saved":"Note deleted";
    }
    function snapshot(){
      const urls=tabs().filter(t=>!t.hidden&&!t.userContextId).map(t=>safeLink(t.linkedBrowser.currentURI.spec)?.href).filter(Boolean);
      if(!urls.length || urls.length>50)throw Error("Save 1–50 visible web tabs outside containers.");
      const data=read("sessions");
      data.unshift({date:Date.now(),urls});
      write("sessions",data.slice(0,10)); timeline();
    }
    function timeline(){
      const data=read("sessions");
      list.replaceChildren();
      button("← Back",render);
      heading("Sessions · latest 10");
      if(!data.length)status.textContent="No saved sessions yet.";
      data.forEach((row,i)=>{
        button(new Date(row.date).toLocaleString()+" · "+row.urls.length+" tabs",()=>{
          const urls=row.urls.map(safeLink);
          if(!urls.length||urls.length>50||urls.some(u=>!u))throw Error("Invalid snapshot");
          if(Services.prompt.confirm(window,"Open saved tabs?",urls.map(u=>u.hostname).join("\n")))
            for(const u of urls)gBrowser.addWebTab(u.href,{inBackground:true});
        });
        button("Delete snapshot",()=>{
          const latest=read("sessions");
          write("sessions",latest.filter(s=>s.date!==row.date)); timeline();
        });
      });
    }
    function heading(text){
      const h=html("h3");h.textContent=text;h.style.cssText="margin:18px 4px 6px;font-size:13px;color:var(--fg-accent)";list.append(h);
    }
    function button(text,run){
      const b=html("button");b.textContent=text;b.title=text;
      b.style.cssText="display:block;width:100%;text-align:left;background:var(--fg-field,#171923);color:inherit;padding:8px;margin:4px 0;border:0;border-radius:7px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;cursor:pointer";
      b.onclick=async()=>{try{status.textContent="";await run();}catch(e){status.textContent=e.message;}};
      list.append(b);return b;
    }
    const searchService=()=>ChromeUtils.importESModule("moz-src:///toolkit/components/search/SearchService.sys.mjs").SearchService;
    async function addSearch(){
      const name={value:""},url={value:"https://"};
      if(!Services.prompt.prompt(window,"New search engine","Name",name,null,{}) ||
         !Services.prompt.prompt(window,"New search engine","HTTPS search URL, e.g. https://example.org/search?q=%s",url,null,{}))return;
      const form=engineForm(name.value,url.value);
      await searchService().init();
      if(searchService().getEngineByName(form.name))throw Error("That name is already in use.");
      if(!Services.prompt.confirm(window,"Add search engine","Send searches to "+new URL(form.url).origin+" when you select "+form.name+"?"))return;
      await searchService().addUserEngine(form);
      status.textContent="Added "+form.name+". Your default has not changed.";
    }
    let generation=0;
    async function resources(){
      const ticket=++generation;
      const report=await ChromeUtils.requestProcInfo();
      if(ticket!==generation)return;
      list.replaceChildren();
      button("Back to Desk",open);
      button("Refresh usage",resources);
      status.textContent="Process totals can be shared by tabs. CPU time is cumulative. Select a tab to switch.";
      const procs=new Map([report,...report.children].map(p=>[p.pid,p]));
      const rows=tabs().filter(t=>!t.hidden).map(t=>{
        const pid=t.hasAttribute("pending")?null:t.linkedBrowser.browsingContext?.currentWindowGlobal?.osPid;
        return {t,p:procs.get(pid)};
      });
      for(const {t,p} of rows.sort((a,b)=>(b.p?.memory||0)-(a.p?.memory||0))){
        const item=button(t.label,()=>{if(t.isConnected&&!t.hidden)gBrowser.selectedTab=t;});
        item.style.whiteSpace="normal";
        item.append(html("br"),processLabel(p));
      }
    }
    async function reportFile(file){
      if(!Services.prompt.confirm(window,"VirusTotal lookup","Calculate SHA-256 for "+PathUtils.filename(file)+" and share only the hash with VirusTotal? The hash can identify the file. No file is uploaded."))return;
      const hash=await IOUtils.computeHexDigest(file,"sha256");
      if(!/^[a-f0-9]{64}$/.test(hash))throw Error("Could not verify the file hash.");
      gBrowser.selectedTab=gBrowser.addTrustedTab("https://www.virustotal.com/gui/file/"+hash);
    }
    async function recentDownloads(){
      const ticket=++generation;
      const {Downloads}=ChromeUtils.importESModule("resource://gre/modules/Downloads.sys.mjs");
      const history=await (await Downloads.getList(Downloads.PUBLIC)).getAll();
      if(ticket!==generation)return;
      list.replaceChildren();button("Back to Desk",open);
      const entries=history.filter(d=>d.succeeded && d.target.exists && !d.source.isPrivate)
        .sort((a,b)=>b.startTime-a.startTime).slice(0,10);
      status.textContent=entries.length?"Select a completed download to confirm a VirusTotal hash lookup.":"No completed downloads available.";
      for(const d of entries)button(PathUtils.filename(d.target.path),()=>reportFile(d.target.path));
    }
    function named(move){
      const value={value:""};
      if(Services.prompt.prompt(window,"Workspace","Name (up to 36 characters)",value,null,{}))activate(value.value.trim(),move);
    }
    function render(){
      generation++;
      const q=input.value.trim().toLowerCase();
      list.replaceChildren();status.textContent="";
      const action=(name,run)=>{if(name.toLowerCase().includes(q))button(name,run);};
      if(!q)heading("Frocko Desk");
      for(const [name,id] of [["Bookmarks","Browser:ShowAllBookmarks"],["History","Browser:ShowAllHistory"],["Downloads","Tools:Downloads"],["Screenshot · region or full page","Browser:Screenshot"]])
        action(name,()=>{if(id==="Browser:Screenshot")panel.hidden=true;document.getElementById(id).doCommand();});
      function openTool(url){
        gBrowser.selectedTab=gBrowser.addTrustedTab(url);
        panel.hidden=true;
      }
      action("Translate this page",()=>{panel.hidden=true;document.getElementById("cmd_translate").doCommand();});
      action("Translate text · Gecko",()=>document.getElementById("cmd_openAboutTranslations").doCommand());
      action("Add custom search engine",addSearch);
      action("Tab resource usage",resources);
      action("Recent downloads · VirusTotal",recentDownloads);
      action("Manage custom search engines",()=>openTool("about:preferences#search"));
      action("Task manager · tabs and processes",()=>openTool("about:processes"));
      action("Privacy · protections report",()=>openTool("about:protections"));
      action("Picture-in-picture · toggle video",()=>{
        panel.hidden=true;
        document.getElementById("View:PictureInPicture").doCommand();
      });
      action("Reopen closed tab",()=>window.undoCloseTab());
      action("Collapse other tab groups",()=>{
        const current=gBrowser.selectedTab.group;
        for(const group of new Set(tabs().map(t=>t.group).filter(Boolean)))
          if(group!==current)group.collapsed=true;
      });
      action("Expand tab groups",()=>{
        for(const group of new Set(tabs().map(t=>t.group).filter(Boolean)))group.collapsed=false;
      });
      if(Services.prefs.getBoolPref("browser.tabs.splitView.enabled",false))
        action("Split view · two selected tabs",()=>{
          const pair=[...gBrowser.selectedTabs];
          if(pair.length!==2 || pair.some(t=>t.pinned || t.hidden || (t.splitview || t.splitView) || t.group))
            throw Error("Ctrl-click two visible, unpinned tabs outside groups and split views.");
          const first=gBrowser.selectedTab;
          gBrowser.addTabSplitView([first,pair.find(t=>t!==first)],{insertBefore:first,trigger:"menu_open"});
          panel.hidden=true;
        });
      action("Toggle dark mode for this site",toggleDark);
      action("Site note · read or edit",note);
      action("Save session · visible web tabs",snapshot);
      action("Session timeline",timeline);
      if(!q)heading("Workspaces · "+current);
      action("New workspace",()=>named(false));
      action("Move active tab to workspace",()=>named(true));
      action("Show all tabs",showAll);
      for(const name of new Set([fallback,...tabs().map(group)]))
        action("Switch · "+name+" ("+tabs().filter(t=>group(t)===name).length+")",()=>activate(name));
      if(!q)heading("Media");
      action("Refresh media",render);
      for(const t of tabs()){
        const m=t.linkedBrowser.browsingContext?.mediaController;
        if(!m?.isAnyMediaBeingControlled&&!t.soundPlaying&&!t.muted)continue;
        if(m?.isAnyMediaBeingControlled)action((m.isPlaying?"Pause · ":"Play · ")+t.label,()=>{m.generateMediaControlKey("playpause");window.setTimeout(render,300);});
        action((t.muted?"Unmute · ":"Mute · ")+t.label,()=>{t.toggleMuteAudio();render();});
      }
      if(!list.childElementCount)status.textContent="No matching commands";
    }
    function open(){panel.hidden=false;input.value="";render();input.focus();}
    launcher.addEventListener("command",()=>{if(panel.hidden)open();else panel.hidden=true;});
    window.addEventListener("keydown",e=>{
      if(e.ctrlKey&&!e.shiftKey&&!e.altKey&&e.key.toLowerCase()==="k"){
        e.preventDefault();e.stopImmediatePropagation();open();
      }
    },true);
    input.oninput=render;
    panel.addEventListener("keydown",e=>{
      if(e.key==="Escape"){panel.hidden=true;gBrowser.selectedBrowser.focus();}
      if(e.key==="Enter"&&e.target===input)list.querySelector("button")?.click();
      if(["ArrowUp","ArrowDown"].includes(e.key)){
        e.preventDefault();const buttons=[...list.querySelectorAll("button")];
        const index=buttons.indexOf(e.target);
        buttons[(index+(e.key==="ArrowDown"?1:index<0?0:-1)+buttons.length)%buttons.length]?.focus();
      }
    });
    gBrowser.tabContainer.addEventListener("TabOpen",e=>{
      if(current!==fallback)store.setCustomTabValue(e.target,key,current);
    });
    for(const event of ["TabSelect","TabClose","TabOpen","TabAttrModified"])
      gBrowser.tabContainer.addEventListener(event,()=>{
        if(!switching&&!panel.hidden&&!input.value&&list.firstChild?.localName!=="button"&&!panel.contains(document.activeElement))
          window.setTimeout(render,100);
      });
    window.addEventListener("fullscreen",()=>{if(window.fullScreen)panel.hidden=true;});
  });
})();

