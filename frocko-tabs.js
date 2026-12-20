;(() => {
  const web = tab => /^https?:\/\//i.test(tab.linkedBrowser.currentURI.spec);
  function eligible(tab, now, delay) {
    return tab.isConnected && !tab.selected && !tab.multiselected && !tab.pinned &&
      !tab.closing && !tab.hidden && !tab.undiscardable && !tab.pictureinpicture &&
      !tab.soundPlaying && !tab.muted && !tab.splitview && !tab.splitView && !tab.closest("tab-split-view-wrapper") &&
      !["pending","busy","sharing","soundplaying","activemedia-blocked","pictureinpicture"].some(a => tab.hasAttribute(a)) &&
      tab.lastAccessed > 0 && now-tab.lastAccessed >= delay &&
      tab.linkedBrowser.isConnected && tab.linkedBrowser.isRemoteBrowser && web(tab);
  }
  function review(tabs, now) {
    const seen = new Set(), result = [];
    for (const tab of [...tabs].sort((a,b) => b.lastAccessed-a.lastAccessed)) {
      if (!web(tab) || tab.closing || tab.hidden) continue;
      const key = tab.userContextId+"|"+tab.linkedBrowser.currentURI.spec;
      const duplicate = seen.has(key);
      seen.add(key);
      if (!tab.selected && !tab.pinned && (duplicate || now-tab.lastAccessed >= 86400000))
        result.push({tab, duplicate});
    }
    return result;
  }
  if (typeof window === "undefined") {
    module.exports = {eligible, review};
    return;
  }
  delayedStartupPromise.then(() => {
    if (PrivateBrowsingUtils.isWindowPrivate(window)) return;
    const menu = document.createXULElement("menu");
    menu.id = "frocko-review";
    menu.setAttribute("label","Review duplicate and idle tabs");
    const popup = document.createXULElement("menupopup");
    menu.append(popup);
    document.getElementById("tabContextMenu").append(menu);
    popup.addEventListener("popupshowing", () => {
      popup.replaceChildren();
      for (const {tab,duplicate} of review(gBrowser.tabs, Date.now())) {
        const item = document.createXULElement("menuitem");
        item.setAttribute("label",(duplicate ? "Duplicate" : "Idle 24h+")+" · "+tab.label.slice(0,70));
        item.addEventListener("command", () => {
          if (tab.isConnected && !tab.closing) gBrowser.selectedTab = tab;
        });
        popup.append(item);
      }
      if (!popup.childElementCount) {
        const empty = document.createXULElement("menuitem");
        empty.setAttribute("disabled","true");
        empty.setAttribute("label","No duplicate or idle tabs");
        popup.append(empty);
      }
    });
    if (!Services.prefs.getBoolPref("frocko.sleep",false)) return;
    const delay = Math.max(300000, Services.prefs.getIntPref("browser.tabs.min_inactive_duration_before_unload",600000));
    const {webrtcUI} = ChromeUtils.importESModule("resource:///modules/webrtcUI.sys.mjs");
    const {SessionStore} = ChromeUtils.importESModule("moz-src:///browser/components/sessionstore/SessionStore.sys.mjs");
    const safe = tab => eligible(tab,Date.now(),delay) &&
      !webrtcUI.browserHasStreams(tab.linkedBrowser) &&
      tab.linkedBrowser.browsingContext?.currentWindowGlobal?.hasActivePeerConnections() === false;
    let running = false;
    async function sweep() {
      if (running || window.closed) return;
      running = true;
      try {
        for (const tab of [...gBrowser.tabs].sort((a,b)=>a.lastAccessed-b.lastAccessed)) {
          if (!safe(tab)) continue;
          const uri = tab.linkedBrowser.currentURI.spec;
          await gBrowser.prepareDiscardBrowser(tab);
          if (window.closed || !safe(tab) || tab.linkedBrowser.currentURI.spec !== uri) continue;
          const state = JSON.parse(SessionStore.getTabState(tab));
          if (state.formdata || state.entries?.some(e=>e.formdata || e.postdata_b64)) continue;
          if (gBrowser.discardBrowser(tab,{renderDiscarded:true})) break;
        }
      } finally { running = false; }
    }
    const timer = window.setInterval(sweep,60000);
    window.addEventListener("unload",()=>window.clearInterval(timer),{once:true});
  });
})();
