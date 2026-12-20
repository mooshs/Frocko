const assert = require('node:assert/strict');
const fs = require('node:fs');
const source = fs.readFileSync('Settings.html','utf8').replaceAll('\r\n','\n');
const editor = source.slice(source.lastIndexOf("(()=>{\n const canvas="),source.lastIndexOf('</script>'));
const elements = {};
const $ = id => elements[id] ??= {};
let box, saved, closed=false;
Object.assign($('shot'), {
  getContext:()=>({clearRect(){box=null},drawImage(){},fillRect(...coords){box=coords}}),
  getBoundingClientRect:()=>({left:10,top:20,width:100,height:60}),
  setPointerCapture(){}, toBlob(fn){fn(new Blob())}
});
const createImageBitmap = async()=>({width:200,height:120,close(){closed=true}});
const document={createElement:()=>({click(){saved=this.download}})};
const setTimeout=fn=>fn();
eval(editor);
(async()=>{
  const picker=$('shotFile'), canvas=$('shot');
  picker.files=[{size:1,type:'image/svg+xml'}];
  await picker.onchange();
  assert(canvas.hidden && $('shotSave').disabled);
  picker.files=[{size:100,type:'image/png'}];
  await picker.onchange();
  assert(!canvas.hidden);
  canvas.onpointerdown({isPrimary:true,button:0,clientX:20,clientY:30});
  canvas.onpointerup({isPrimary:true,clientX:50,clientY:50});
  assert.deepEqual(box,[20,20,60,40]);
  $('shotSave').onclick();
  assert.equal(saved,'Frocko-edited.png');
  $('shotUndo').onclick();
  assert.equal(box,null);
  $('shotClear').onclick();
  assert(closed && canvas.hidden && $('shotSave').disabled);
  console.log('Editor selection, scaling, PNG export, undo and clear passed');
})();
