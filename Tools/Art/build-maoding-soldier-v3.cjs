const fs=require('fs'),path=require('path'),crypto=require('crypto');
const sharp=require('C:/Users/Administrator/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
const root='E:/xx/SHW',project=root+'/TEngine/UnityProject';
const source=project+'/Assets/AssetOther/Layer Lab/2D Characters-Cute Adventurers';
const doc=root+'/Doc/Art/JieMao/V3/MaoDing',out=project+'/Assets/AssetRaw/Actor/JieMao/MaoDingV3';
const concept='C:/Users/Administrator/.codex/generated_images/01a1ca99-d6d7-7fa0-b9d4-698dcf294117/exec-ccd0cde9-d95e-47c1-80e6-e39ffe2c4f38.png';
const clone=x=>JSON.parse(JSON.stringify(x));
const specs=[
{name:'hood',skin:'skin_6',w:78,h:70,col:0,row:0},
{name:'body',skin:'skin_3',w:62,h:55,col:1,row:0},
{name:'body2',skin:'skin_3',w:76,h:53,col:2,row:0},
{name:'pelvis',skin:'skin_3',w:47,h:38,col:0,row:1},
{name:'arm',skin:'skin_6',w:32,h:21,col:1,row:1},
{name:'arm_',skin:'skin_6',w:24,h:22,col:2,row:1},
{name:'leg',skin:'skin_3',w:16,h:24,col:0,row:2},
{name:'eye',skin:'skin_6',w:20,h:20,col:1,row:2},
{name:'eye2',skin:'skin_6',w:19,h:18,col:2,row:2}
].map(s=>({...s,left:s.col*512+Math.round((512-s.w*5)/2),top:s.row*512+Math.round((512-s.h*5)/2)}));
function safeRoot(p){const r=path.resolve(root),t=path.resolve(p);if(!t.startsWith(r+path.sep))throw Error('Outside workspace '+p);return t;}
function write(p,data){safeRoot(p);fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,data);}
function fileHash(p){return crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');}
async function template(){
fs.mkdirSync(doc+'/Source',{recursive:true});fs.copyFileSync(concept,doc+'/Source/approved-concept.png');
const layers=[];
for(const s of specs){
let file=source+'/Spine/redhood/'+s.skin+'/'+s.name+'.png';
if(['hood','eye','eye2'].includes(s.name))file=project+'/Assets/AssetRaw/Actor/JieMao/MaoDingV2/PartsNative/maoding/'+s.name+'.png';
const im=await sharp(file).resize(s.w*5,s.h*5,{kernel:'nearest'}).png().toBuffer();
layers.push({input:im,left:s.left,top:s.top});
}
const labels=specs.map(s=>'<text x="'+(s.col*512+256)+'" y="'+(s.row*512+40)+'" text-anchor="middle">'+s.name+' '+s.w+'x'+s.h+'</text><rect x="'+s.left+'" y="'+s.top+'" width="'+(s.w*5)+'" height="'+(s.h*5)+'" fill="none" stroke="#aaa" stroke-width="1" stroke-dasharray="5 5"/>').join('');
const svg='<svg width="1536" height="1536" xmlns="http://www.w3.org/2000/svg"><g stroke="#999" stroke-width="1"><path d="M512 0V1536M1024 0V1536M0 512H1536M0 1024H1536"/></g><g font-family="Arial" font-size="24" fill="#333">'+labels+'</g></svg>';
layers.push({input:Buffer.from(svg),left:0,top:0});
await sharp({create:{width:1536,height:1536,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite(layers).png().toFile(doc+'/Source/registered-template.png');
write(doc+'/cut-layout.json',JSON.stringify({canvas:1536,cell:512,scale:5,specs},null,2));
const original=JSON.parse(fs.readFileSync(source+'/Export/redhood.json','utf8'));
write(doc+'/source-audit.json',JSON.stringify({sourceHash:fileHash(source+'/Export/redhood.json'),spineHash:fileHash(source+'/Spine/redhood.spine'),otherPrefabs:Object.fromEntries(['YuYan','BaiLu','YeHang'].map(n=>[n,fileHash(project+'/Assets/AssetRaw/Actor/JieMao/Prefabs/'+n+'.prefab')]))},null,2));
console.log(JSON.stringify({template:doc+'/Source/registered-template.png',doc,out}));
}
async function pack(parts){
let x=8,y=8,rh=0,W=1024,H=1024,layers=[];
let atlas='jiemao.png\nsize: '+W+','+H+'\nformat: RGBA8888\nfilter: Linear,Linear\nrepeat: none\npma: false\n';
for(const p of parts){if(x+p.w+8>W){x=8;y+=rh+16;rh=0;}if(y+p.h+8>H)throw Error('Atlas overflow');layers.push({input:p.png,left:x,top:y});atlas+=p.name+'\n  rotate: false\n  xy: '+x+', '+y+'\n  size: '+p.w+', '+p.h+'\n  orig: '+p.w+', '+p.h+'\n  offset: 0, 0\n  index: -1\n';x+=p.w+16;rh=Math.max(rh,p.h);}
await sharp({create:{width:W,height:H,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite(layers).png().toFile(out+'/jiemao.png');write(out+'/jiemao.atlas.txt',atlas);
}
async function assemble(sheet){
fs.mkdirSync(out+'/Parts/maoding',{recursive:true});fs.mkdirSync(out+'/PartsNative/maoding',{recursive:true});
fs.copyFileSync(sheet,doc+'/Source/registered-paint.png');
const md=await sharp(sheet).metadata(),scale=md.width/1536;if(md.width!==md.height)throw Error('Sheet must be square');
const parts=[];
for(const s of specs){
const pad=s.name==='leg'?6:0; const box={left:Math.round((s.left-pad)*scale),top:Math.round((s.top-pad)*scale),width:Math.round((s.w*5+pad*2)*scale),height:Math.round((s.h*5+pad*2)*scale)};
const png=await sharp(sheet).extract(box).ensureAlpha().resize(s.w*4,s.h*4,{fit:'fill'}).png().toBuffer();
write(out+'/Parts/maoding/'+s.name+'.png',png);
await sharp(png).resize(s.w,s.h).png().toFile(out+'/PartsNative/maoding/'+s.name+'.png');
parts.push({name:'maoding/'+s.name,w:s.w*4,h:s.h*4,png});
}
const eye=parts.find(p=>p.name==='maoding/eye');
const other=await sharp(eye.png).flop().png().toBuffer();write(out+'/Parts/maoding/eye_.png',other);
await sharp(other).resize(20,20).png().toFile(out+'/PartsNative/maoding/eye_.png');
parts.push({name:'maoding/eye_',w:eye.w,h:eye.h,png:other});
const shadow=await sharp(source+'/Spine/redhood/shadow.png').png().toBuffer(),sm=await sharp(shadow).metadata();
write(out+'/Parts/shadow.png',shadow);write(out+'/PartsNative/shadow.png',shadow);parts.push({name:'shadow',w:sm.width,h:sm.height,png:shadow});
await pack(parts);
const original=JSON.parse(fs.readFileSync(source+'/Export/redhood.json','utf8')),knight=original.skins.find(s=>s.name==='skin_3'),human=original.skins.find(s=>s.name==='skin_6');
const data=clone(original),attachments={};
for(const slot of ['shadow','body','pelvis','leg','leg2'])attachments[slot]=clone(knight.attachments[slot]);
for(const slot of ['hood','arm2','arm_','eye','eye_'])attachments[slot]=clone(human.attachments[slot]);
for(const [slot,atts]of Object.entries(attachments))for(const [key,a]of Object.entries(atts)){a.name=slot==='shadow'?'shadow':'maoding/'+path.basename(a.name||a.path||key);a.path=a.name;}
data.skins=[{name:'maoding',attachments}];data.skeleton.hash='maoding-soldier-v3';data.skeleton.images='./PartsNative/';delete data.skeleton.audio;
write(out+'/jiemao.json',JSON.stringify(data));
let editor=fs.readFileSync(project+'/Assets/Editor/JieMao/MaoDingNativeSkinBuilder.cs','utf8')
.replaceAll('MaoDingNativeSkinBuilder','MaoDingSoldierSkinBuilder')
.replaceAll('MaoDingV2','MaoDingV3').replaceAll('V2/MaoDing','V3/MaoDing')
.replaceAll('MaoDingNativePreview','MaoDingSoldierPreview')
.replaceAll('Rebuild MaoDing Native Skin','Rebuild MaoDing Soldier Skin')
.replace('if (busy ||','if (Application.isBatchMode || busy ||');
write(project+'/Assets/Editor/JieMao/MaoDingSoldierSkinBuilder.cs',editor);
write(doc+'/build-request.txt','maoding-soldier-v3-first');
write(doc+'/prompts.json',JSON.stringify({method:'built-in imagegen',template:doc+'/Source/registered-template.png',concept:doc+'/Source/approved-concept.png',paint:sheet,registration:'Fixed source canvases. No independent alpha trimming. Knight body/body2/pelvis/leg meshes; original human head/hands/eyes. Original bones, slots and animations.'},null,2));
console.log(JSON.stringify({out,parts:parts.length,template:'knight body + human head/hands',unchangedAnimations:Object.keys(data.animations)}));
}
async function render(){
const frames=JSON.parse(fs.readFileSync(doc+'/validated-frames.json','utf8'));
const atlas=await sharp(out+'/jiemao.png').ensureAlpha().raw().toBuffer({resolveWithObject:true}),W=640,H=640,S=4.3,CX=5,CY=47;
const tex=atlas.data,TW=atlas.info.width,TH=atlas.info.height;
fs.mkdirSync(doc+'/SoftwareFrames',{recursive:true});
function paintTriangle(buf,vs,uvs,ids){
const v=ids.map(i=>[(vs[i*2]-CX)*S+W/2,H/2-(vs[i*2+1]-CY)*S]);
const uv=ids.map(i=>[uvs[i*2]*TW,uvs[i*2+1]*TH]);
const [a,b,c]=v,den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1]);if(Math.abs(den)<1e-9)return;
let minX=Math.max(0,Math.floor(Math.min(...v.map(p=>p[0])))),maxX=Math.min(W-1,Math.ceil(Math.max(...v.map(p=>p[0]))));
let minY=Math.max(0,Math.floor(Math.min(...v.map(p=>p[1])))),maxY=Math.min(H-1,Math.ceil(Math.max(...v.map(p=>p[1]))));
for(let y=minY;y<=maxY;y++)for(let x=minX;x<=maxX;x++){
const w0=((b[1]-c[1])*(x+.5-c[0])+(c[0]-b[0])*(y+.5-c[1]))/den;
const w1=((c[1]-a[1])*(x+.5-c[0])+(a[0]-c[0])*(y+.5-c[1]))/den,w2=1-w0-w1;
if(w0<0||w1<0||w2<0)continue;
const tx=Math.max(0,Math.min(TW-1,Math.floor(uv[0][0]*w0+uv[1][0]*w1+uv[2][0]*w2)));
const ty=Math.max(0,Math.min(TH-1,Math.floor(uv[0][1]*w0+uv[1][1]*w1+uv[2][1]*w2))),ti=(ty*TW+tx)*4,bi=(y*W+x)*4,al=tex[ti+3]/255;
for(let k=0;k<3;k++)buf[bi+k]=Math.round(tex[ti+k]*al+buf[bi+k]*(1-al));
}}
for(const f of frames){const buf=Buffer.alloc(W*H*4);for(let i=0;i<buf.length;i+=4){buf[i]=235;buf[i+1]=232;buf[i+2]=225;buf[i+3]=255;}
for(const p of f.polygons)for(let i=0;i<p.triangles.length;i+=3)paintTriangle(buf,p.vertices,p.uvs,p.triangles.slice(i,i+3));
await sharp(buf,{raw:{width:W,height:H,channels:4}}).png().toFile(doc+'/SoftwareFrames/'+f.clip+'_'+String(f.index).padStart(2,'0')+'.png');}
console.log('Rendered '+frames.length+' sampled poses from project Spine runtime.');
}
async function finalize(){
const statusPath=doc+'/unity-build-status.json';let unity=null,framesDir=doc+'/SoftwareFrames',software=true;
if(fs.existsSync(statusPath)){unity=JSON.parse(fs.readFileSync(statusPath,'utf8'));if(unity.success){framesDir=doc+'/PreviewFrames';software=false;}}
const tileSize=180,tiles=[];
for(let row=0;row<4;row++){const clip=['idle','run','die','die2'][row];for(let i=0;i<8;i++)tiles.push({input:await sharp(framesDir+'/'+clip+'_'+String(i).padStart(2,'0')+'.png').resize(tileSize,tileSize).png().toBuffer(),left:i*tileSize,top:row*tileSize});}
await sharp({create:{width:8*tileSize,height:4*tileSize,channels:4,background:'#ebe8e1'}}).composite(tiles).png().toFile(doc+'/contact-sheet.png');
for(const clip of ['idle','run','die2']){
const raws=[];for(let i=0;i<8;i++)raws.push(await sharp(framesDir+'/'+clip+'_'+String(i).padStart(2,'0')+'.png').resize(512,512).ensureAlpha().raw().toBuffer());
await sharp(Buffer.concat(raws),{raw:{width:512,height:512*8,channels:4,pageHeight:512}}).gif({delay:clip==='run'?70:clip==='idle'?140:[90,90,90,90,90,90,90,650],loop:0,effort:6}).toFile(doc+'/maoding-'+clip+'.gif');
}
const sequence=[...Array.from({length:8},(_,i)=>['idle',i,140]),...Array.from({length:16},(_,i)=>['run',i%8,70]),...Array.from({length:8},(_,i)=>['die2',i,i===7?800:90])],raws=[];
for(const [clip,index] of sequence)raws.push(await sharp(framesDir+'/'+clip+'_'+String(index).padStart(2,'0')+'.png').resize(512,512).ensureAlpha().raw().toBuffer());
await sharp(Buffer.concat(raws),{raw:{width:512,height:512*raws.length,channels:4,pageHeight:512}}).gif({delay:sequence.map(s=>s[2]),loop:0,effort:6}).toFile(doc+'/maoding-actions.gif');
fs.copyFileSync(framesDir+'/idle_00.png',doc+'/maoding-idle.png');
const orig=JSON.parse(fs.readFileSync(source+'/Export/redhood.json','utf8')),data=JSON.parse(fs.readFileSync(out+'/jiemao.json','utf8'));
for(const key of ['bones','slots'])if(JSON.stringify(orig[key])!==JSON.stringify(data[key]))throw Error('Original '+key+' changed'); const compared=clone(data.animations);delete compared.die2.slots.arm2;delete compared.die2.slots.arm_;if(JSON.stringify(compared)!==JSON.stringify(orig.animations))throw Error('Unexpected animation changes');
const frames=JSON.parse(fs.readFileSync(doc+'/validated-frames.json','utf8')),run=frames.filter(f=>f.clip==='run'),distinct=new Set(run.map(f=>JSON.stringify(f.polygons.map(p=>p.vertices)))).size;
if(distinct<2)throw Error('Static run');
const audit=JSON.parse(fs.readFileSync(doc+'/source-audit.json','utf8'));
if(audit.sourceHash!==fileHash(source+'/Export/redhood.json')||audit.spineHash!==fileHash(source+'/Spine/redhood.spine'))throw Error('Original asset changed');
for(const [n,h]of Object.entries(audit.otherPrefabs))if(fileHash(project+'/Assets/AssetRaw/Actor/JieMao/Prefabs/'+n+'.prefab')!==h)throw Error('Other operative changed '+n);
const report={success:true,renderedBy:software?'software rasterization of project Spine runtime geometry':'Unity Editor',bones:data.bones.length,slots:data.slots.length,newSlots:0,template:'skin_3 clothing/pelvis/legs + skin_6 head/empty hands/eyes',originalBoneAnimationTimelinesUnchanged:true,additionalDie2HandAttachmentSwitches:true,sampledPoses:frames.length,runDistinctPoses:distinct,originalFilesUnchanged:true,otherOperativesUnchanged:true,unity};
write(doc+'/validation-report.json',JSON.stringify(report,null,2));
write(doc+'/README.md','# 铆钉士兵衣裤试装 V3\n\n本版仅试装铆钉，采用士兵 skin_3 的身体、倒地身体、腰胯和两条腿，结合原包 skin_6 的独立头部、空手和眼睛。\n\n保留原有 42 根骨骼、21 个插槽和全部 7 个骨骼动画。为倒地姿势增加两只空手的附件切换；附件几何与偏移见 attachment-adjustments.json。新贴图固定在原始画布内定位，不逐块裁掉透明边后重新拼接。\n\n原画与贴图源文件见 Source；Parts 为四倍分辨率制作图，PartsNative 为原尺寸注册图，可供 Spine JSON 导入。\n\nUnity 资产：Assets/AssetRaw/Actor/JieMao/MaoDingV3；预览场景 MaoDingSoldierPreview.unity；预制体 Prefabs/MaoDing.prefab。\n\n当前预览来源：'+report.renderedBy+'。contact-sheet.png 从上到下是 idle、run、die、die2，每行 8 帧。\n\n使用内置 imagegen 绘制贴图。绘图约束与源图记录见 prompts.json。此为试装版，最终以组合动画效果审核。\n');
console.log(JSON.stringify(report));
}
(async()=>{const mode=process.argv[2];if(mode==='template')await template();else if(mode==='assemble')await assemble(process.argv[3]);else if(mode==='render')await render();else if(mode==='finalize')await finalize();else throw Error('Mode: template, assemble sheet.png, render, finalize');})().catch(e=>{console.error(e);process.exitCode=1;});
