const fs=require('fs'), assert=require('node:assert/strict');
const code=fs.readFileSync("Assets/Editor/OutpostAudio.js.txt","utf8").split("var outpostSound =")[0];
const make=Function(code+"\nreturn createOutpostAudio;")();
// Run from project root. Supply the Unity webgl.data file, before Brotli compression.
if(!process.argv[2]) throw new Error("Usage: node Tools/test_douyin_audio.cjs <path/to/webgl.data>");
const data=fs.readFileSync(process.argv[2]);
let count=0,state=1,read=0,exact=0,freed=0;
const adapter={_JS_Sound_Load:()=>11,_JS_Sound_GetLoadState:()=>state,_JS_Sound_GetLength:()=>{read++;return exact},_JS_Sound_ReleaseInstance:()=>{freed++}};
const api=make(adapter,()=>data);
for(let pos=0;(pos=data.indexOf("ftypmp42",pos))!==-1;pos+=8) {
  const start=pos-4, moov=data.indexOf("moov",pos)-4, size=moov+data.readUInt32BE(moov)-start;
  api.load(start,size,1,0);state=1;let before=read, estimate=api.length(11);
  assert.ok(estimate>0);assert.equal(read,before);
  state=0;exact=0;assert.equal(api.length(11),estimate);
  exact=23456;assert.equal(api.length(11),exact);
  state=2;assert.equal(api.length(11),0);
  api.release(11);state=1;assert.equal(api.length(11),exact);count++;
}
assert.ok(count>0,"No Unity MP4 clips found");assert.equal(freed,count);
for(const invalid of [[0,0],[-1,32],[0,500],[data.length-1,30]]){api.load(...invalid);assert.equal(api.length(11),exact)}
console.log("PASSED",count,"clips, pending/streaming/decoded/failed/released, 4 malformed ranges")

