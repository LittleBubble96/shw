const fs=require('fs'),path=require('path'),sharp=require('C:/Users/Administrator/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
const root='E:/xx/SHW',doc=root+'/Doc/Art/JieMao',v2=doc+'/V2',src=root+'/TEngine/UnityProject/Assets/AssetOther/Layer Lab/2D Characters-Cute Adventurers',asset=root+'/TEngine/UnityProject/Assets/AssetRaw/Actor/JieMao';
const prototype=process.argv.includes('--prototype');
const out=prototype?v2+'/PrototypeExport':asset;
const imageRoot='C:/Users/Administrator/.codex/generated_images/01a1ca99-d6d7-7fa0-b9d4-698dcf294117';
const inputs={maoding:'exec-0e8f6266-c8e4-45dc-a63d-bba202e71eab.png'};
const roles=['maoding','yuyan','bailu','yehang'];
const clone=x=>JSON.parse(JSON.stringify(x));
async function main(){
const layout=JSON.parse(fs.readFileSync(v2+'/Template/layout.json','utf8'));
const source=JSON.parse(fs.readFileSync(src+'/Export/redhood.json','utf8'));
const base=source.skins.find(s=>s.name==='skin_6');
fs.mkdirSync(out+'/PartsV2',{recursive:true});
let packed=[],manifest=[];
for(const id of roles){
 const input=inputs[id]|| (prototype?inputs.maoding:null);if(!input)throw new Error('Missing V2 art for '+id);
 const file=imageRoot+'/'+input;
 if(!prototype)fs.copyFileSync(file,v2+'/Source/'+id+'-registered-sheet.png');
 const meta=await sharp(file).metadata();
 fs.mkdirSync(out+'/PartsV2/'+id,{recursive:true});
 for(const spec of layout.specs){
  const r=meta.width/1536;
  let crop={left:Math.round(spec.left*r),top:Math.round(spec.top*r),width:Math.round(spec.w*r),height:Math.round(spec.h*r)};
  const w=spec.width*4,h=spec.height*4;
  const color=await sharp(file).extract(crop).resize(w,h,{fit:'fill'}).removeAlpha().raw().toBuffer();
  const mask=await sharp(src+'/Spine/redhood/skin_6/'+spec.name+'.png').ensureAlpha().resize(w,h,{kernel:'nearest'}).extractChannel(3).raw().toBuffer();
  const png=await sharp(color,{raw:{width:w,height:h,channels:3}}).joinChannel(mask,{raw:{width:w,height:h,channels:1}}).png().toBuffer();
  fs.writeFileSync(out+'/PartsV2/'+id+'/'+spec.name+'.png',png);
  packed.push({name:id+'/'+spec.name,w,h,png});
  manifest.push({skin:id,part:spec.name,sourceDimensions:[spec.width,spec.height],outputDimensions:[w,h],fixedCrop:crop,trimmed:false,sourceMask:true});
 }
 // The second eye has its own original registration. Repaint color is shared; canvas and source mask remain independent.
 const normal=packed.find(p=>p.name===id+'/eye');
 const eyeMask=await sharp(src+'/Spine/redhood/skin_6/eye_.png').ensureAlpha().resize(80,80,{kernel:'nearest'}).extractChannel(3).raw().toBuffer();
 const eyeColor=await sharp(normal.png).removeAlpha().raw().toBuffer();
 const other=await sharp(eyeColor,{raw:{width:80,height:80,channels:3}}).joinChannel(eyeMask,{raw:{width:80,height:80,channels:1}}).png().toBuffer();
 packed.push({name:id+'/eye_',w:80,h:80,png:other});fs.writeFileSync(out+'/PartsV2/'+id+'/eye_.png',other);
}
const shadow=await sharp(src+'/Spine/redhood/shadow.png').png().toBuffer(),sm=await sharp(shadow).metadata();
packed.push({name:'shadow',w:sm.width,h:sm.height,png:shadow});fs.writeFileSync(out+'/PartsV2/shadow.png',shadow);
let x=4,y=4,rowH=0,W=2048,H=2048;
const overlays=[];let atlas='jiemao.png\nsize: '+W+','+H+'\nformat: RGBA8888\nfilter: Linear,Linear\nrepeat: none\npma: false\n';
for(const p of packed){if(x+p.w+4>W){x=4;y+=rowH+8;rowH=0;}if(y+p.h+4>H)throw new Error('Atlas overflow');overlays.push({input:p.png,left:x,top:y});atlas+=p.name+'\n  rotate: false\n  xy: '+x+', '+y+'\n  size: '+p.w+', '+p.h+'\n  orig: '+p.w+', '+p.h+'\n  offset: 0, 0\n  index: -1\n';x+=p.w+8;rowH=Math.max(rowH,p.h);}
await sharp({create:{width:W,height:H,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite(overlays).png().toFile(out+'/jiemao.png');
fs.writeFileSync(out+'/jiemao.atlas.txt',atlas);
const data=clone(source);
data.skeleton.hash='jie-mao-native-cut-v2';data.skeleton.images='./PartsV2/';delete data.skeleton.audio;
data.skins=roles.map(id=>{const s=clone(base);s.name=id;delete s.attachments.tail;for(const [slot,ats]of Object.entries(s.attachments))for(const [key,a]of Object.entries(ats)){const part=path.basename(a.name||a.path||key);a.name=slot==='shadow'?'shadow':id+'/'+part;a.path=a.name;}return s;});
fs.writeFileSync(out+'/jiemao.json',JSON.stringify(data));
if(JSON.stringify(data.slots)!==JSON.stringify(source.slots))throw new Error('Original slots changed');
if(JSON.stringify(data.bones)!==JSON.stringify(source.bones))throw new Error('Original bones changed');
if(JSON.stringify(data.animations)!==JSON.stringify(source.animations))throw new Error('Original animation timelines changed');
for(const s of data.skins)for(const [slot,ats]of Object.entries(s.attachments))for(const [key,a]of Object.entries(ats)){const original=clone(base.attachments[slot][key]),test=clone(a);delete original.name;delete original.path;delete test.name;delete test.path;if(JSON.stringify(original)!==JSON.stringify(test))throw new Error('Template geometry changed '+slot+'/'+key);}
fs.writeFileSync(v2+'/'+(prototype?'prototype':'attachment')+'-manifest.json',JSON.stringify({template:'skin_6',bones:data.bones.length,slots:data.slots.length,sourceAnimationsUnchanged:true,geometryUnchanged:true,scale:4,parts:manifest},null,2));
if(!prototype)fs.writeFileSync(doc+'/build-request.txt','q-skins-v2-native-cut');
console.log(JSON.stringify({out,prototype,bones:data.bones.length,slots:data.slots.length,skins:roles,parts:packed.length}));
}
main().catch(e=>{console.error(e);process.exitCode=1;});