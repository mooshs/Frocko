// Keep the pinned links together if GitHub is unavailable or a release is incomplete.
function latestLinks(release) {
  const tag = release.tag_name;
  if (release.draft || release.prerelease || !/^v\d+\.\d+\.\d+$/.test(tag)) return;
  const v = tag.slice(1).split('.').map(Number);
  const diff = v.map((n,i)=>n-[0,17,0][i]).find(n=>n!==0);
  if (!(diff > 0)) return;
  const repo = 'https://github.com/mooshs/Frocko/releases/';
  const name = 'Frocko-Setup-'+tag.slice(1)+'-x64.exe';
  const url = repo+'download/'+tag+'/'+name;
  const asset = release.assets.find(a=>a.browser_download_url===url);
  if (!asset || !/^sha256:[a-f0-9]{64}$/.test(asset.digest)) return;
  if (!['.sig','.sha256'].every(ext=>release.assets.some(a=>a.browser_download_url===url+ext))) return;
  return {tag,url,notes:repo+'tag/'+tag,report:'https://www.virustotal.com/gui/file/'+asset.digest.slice(7)};
}
if (typeof document !== 'undefined' && location.protocol === 'https:') {
  fetch('https://api.github.com/repos/mooshs/Frocko/releases/latest',{credentials:'omit',referrerPolicy:'no-referrer'})
    .then(r=>r.ok?r.json():null).then(release=>{
      const links = release && latestLinks(release);
      if (!links) return;
      document.querySelector('.hero .tag').textContent='Windows x64 / '+links.tag;
      document.querySelector('.download').href=links.url;
      document.querySelector('.vt').href=links.report;
      document.querySelector('small a').href=links.notes;
    }).catch(()=>{});
}
