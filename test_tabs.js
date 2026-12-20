const assert=require("node:assert/strict");
const {eligible,review}=require("./frocko-tabs.js");
function tab(id=0,url="https://example.org/"){
 return {isConnected:true,lastAccessed:1,userContextId:id,closest:()=>null,hasAttribute:()=>false,
  linkedBrowser:{isConnected:true,isRemoteBrowser:true,currentURI:{spec:url}}};
}
const allowed=t=>eligible(t,300001,300000);
assert(allowed(tab()));
assert(!eligible(tab(),300000,300000));
for(const key of ["selected","multiselected","closing","pinned","undiscardable","pictureinpicture","muted","soundPlaying","hidden","splitview","splitView"])
 assert(!allowed({...tab(),[key]:true}),key);
for(const a of ["pending","busy","sharing","pictureinpicture","soundplaying"])
 assert(!allowed({...tab(),hasAttribute:n=>n===a}),a);
assert(!allowed(tab(0,"about:preferences")));
assert.equal(review([tab(),tab(1)],100).length,0);
assert.equal(review([tab(),tab(0,"https://example.org/#fragment")],100).length,0);
assert.equal(review([tab(),tab()],100).length,1);
assert.equal(review([tab()],86400001).length,1);
console.log("Idle thresholds, protected tabs, containers, exact duplicates and idle review passed");
