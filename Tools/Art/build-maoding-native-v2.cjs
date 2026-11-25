const fs=require('fs'),path=require('path'),sharp=require('C:/Users/Administrator/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
const root='E:/xx/SHW',project=root+'/TEngine/UnityProject',doc=root+'/Doc/Art/JieMao/V2/MaoDing',out=project+'/Assets/AssetRaw/Actor/JieMao/MaoDingV2',src=project+'/Assets/AssetOther/Layer Lab/2D Characters-Cute Adventurers';
const input='C:/Users/Administrator/.codex/generated_images/01a1ca99-d6d7-7fa0-b9d4-698dcf294117/exec-2b8b735b-1dbb-4d29-ab3b-79dd3c2b09c4.png';
const clone=x=>JSON.parse(JSON.stringify(x));
function bounds(data,w,h,threshold=48){let x0=w,y0=h,x1=-1,y1=-1;for(let y=0;y<h;y++)for(let x=0;x<w;x++)if(data[(y*w+x)*4+3]>threshold){x0=Math.min(x0,x);x1=Math.max(x1,x);y0=Math.min(y0,y);y1=Math.max(y1,y);}if(x1<0)throw new Error('Empty paint or template');return {left:x0,top:y0,width:x1-x0+1,height:y1-y0+1};}
async function main(){
fs.mkdirSync(doc+'/Source',{recursive:true});fs.mkdirSync(out+'/Parts',{recursive:true});
fs.copyFileSync(input,doc+'/Source/maoding-native-paint.png');
const layout=JSON.parse(fs.readFileSync(root+'/Doc/Art/JieMao/V2/Template/layout.json','utf8')),im=await sharp(input).metadata(),size=im.width/3,parts=[],audit=[];
for(const spec of layout.specs){
 const w=spec.width*4,h=spec.height*4;
 // Read the paint inside its cell, keeping source registration independent of generated labels/grid.
 const cell={left:Math.round(spec.col*size+size*.035),top:Math.round(spec.row*size+size*.125),width:Math.round(size*.93),height:Math.round(size*.82)};
 const paint=await sharp(input).extract(cell).ensureAlpha().raw().toBuffer({resolveWithObject:true});
 for(let i=3;i<paint.data.length;i+=4)if(paint.data[i]<60)paint.data[i]=0;
 const pb=bounds(paint.data,paint.info.width,paint.info.height,120);
 const original=await sharp(src+'/Spine/redhood/skin_6/'+spec.name+'.png').ensureAlpha().raw().toBuffer({resolveWithObject:true});
 const ob=bounds(original.data,original.info.width,original.info.height,100);
 let pw=ob.width*4,ph=ob.height*4,px=ob.left*4,py=ob.top*4;
 // Eye artwork occupies less of the existing eye canvas; bone position and full canvas stay unchanged.
 if(spec.name==='eye'){const nw=Math.round(pw*.58),nh=Math.round(ph*.8);px+=Math.round((pw-nw)/2);py+=Math.round((ph-nh)/2);pw=nw;ph=nh;}
 if(spec.name==='eye2'){const nw=Math.round(pw*.7),nh=Math.round(ph*.45);px+=Math.round((pw-nw)/2);py+=Math.round((ph-nh)/2);pw=nw;ph=nh;}
 const sprite=await sharp(paint.data,{raw:{width:paint.info.width,height:paint.info.height,channels:4}}).extract(pb).resize(pw,ph,{fit:'fill'}).png().toBuffer();
 const png=await sharp({create:{width:w,height:h,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite([{input:sprite,left:px,top:py}]).png().toBuffer();
 fs.writeFileSync(out+'/Parts/'+spec.name+'.png',png);parts.push({name:'maoding/'+spec.name,w,h,png});
 audit.push({name:spec.name,sourceCanvas:[spec.width,spec.height],outputCanvas:[w,h],originalVisibleBox:ob,paintDestination:[px,py,pw,ph],attachmentTransformsUnchanged:true});
}
const eye=parts.find(p=>p.name==='maoding/eye'),eyeOther=await sharp(eye.png).flop().png().toBuffer();
parts.push({name:'maoding/eye_',w:eye.w,h:eye.h,png:eyeOther});fs.writeFileSync(out+'/Parts/eye_.png',eyeOther);
const shadow=await sharp(src+'/Spine/redhood/shadow.png').png().toBuffer(),sm=await sharp(shadow).metadata();
parts.push({name:'shadow',w:sm.width,h:sm.height,png:shadow});fs.writeFileSync(out+'/Parts/shadow.png',shadow);
const W=1024,H=1024;let x=4,y=4,rh=0;const layers=[];
let atlas='jiemao.png\nsize: '+W+','+H+'\nformat: RGBA8888\nfilter: Linear,Linear\nrepeat: none\npma: false\n';
for(const p of parts){if(x+p.w+4>W){x=4;y+=rh+8;rh=0;}if(y+p.h+4>H)throw new Error('Atlas overflow');layers.push({input:p.png,left:x,top:y});atlas+=p.name+'\n  rotate: false\n  xy: '+x+', '+y+'\n  size: '+p.w+', '+p.h+'\n  orig: '+p.w+', '+p.h+'\n  offset: 0, 0\n  index: -1\n';x+=p.w+8;rh=Math.max(rh,p.h);}
await sharp({create:{width:W,height:H,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite(layers).png().toFile(out+'/jiemao.png');
fs.writeFileSync(out+'/jiemao.atlas.txt',atlas);
const original=JSON.parse(fs.readFileSync(src+'/Export/redhood.json','utf8')),base=original.skins.find(s=>s.name==='skin_6'),data=clone(original),skin=clone(base);
skin.name='maoding';delete skin.attachments.tail;
for(const [slot,atts]of Object.entries(skin.attachments))for(const [key,a]of Object.entries(atts)){a.name=slot==='shadow'?'shadow':'maoding/'+path.basename(a.name||a.path||key);a.path=a.name;}
data.skins=[skin];data.skeleton.hash='maoding-native-cut-v2';data.skeleton.images='./Parts/';delete data.skeleton.audio;
for(const field of ['bones','slots','animations'])if(JSON.stringify(data[field])!==JSON.stringify(original[field]))throw new Error('Source '+field+' changed');
for(const [slot,atts]of Object.entries(skin.attachments))for(const [key,a]of Object.entries(atts)){let one=clone(a),two=clone(base.attachments[slot][key]);delete one.name;delete one.path;delete two.name;delete two.path;if(JSON.stringify(one)!==JSON.stringify(two))throw new Error('Attachment geometry changed '+slot+'/'+key);}
fs.writeFileSync(out+'/jiemao.json',JSON.stringify(data));
fs.writeFileSync(doc+'/native-registration.json',JSON.stringify({template:'skin_6',bones:42,slots:21,newSlots:0,animationsUnchanged:true,meshesAndWeightsUnchanged:true,parts:audit},null,2));
let editor=fs.readFileSync(root+'/Tools/Art/JieMaoSkinBuilder.cs.txt','utf8');
editor=editor.replaceAll('JieMaoSkinBuilder','MaoDingNativeSkinBuilder').replace('Assets/AssetRaw/Actor/JieMao\u0022','Assets/AssetRaw/Actor/JieMao/MaoDingV2\u0022').replace('Doc/Art/JieMao\u0022','Doc/Art/JieMao/V2/MaoDing\u0022').replace('Tools/JieMao/Rebuild Four Operative Skins','Tools/JieMao/Rebuild MaoDing Native Skin').replace('string[] ids={\u0022maoding\u0022,\u0022yuyan\u0022,\u0022bailu\u0022,\u0022yehang\u0022};','string[] ids={\u0022maoding\u0022};').replace('string[] names={\u0022MaoDing\u0022,\u0022YuYan\u0022,\u0022BaiLu\u0022,\u0022YeHang\u0022};','string[] names={\u0022MaoDing\u0022};').replace('sr.transform.position=new Vector3((i-1.5f)*1.05f,0,0);','sr.transform.position=Vector3.zero;').replace('camera.orthographicSize=1.05f;','camera.orthographicSize=.9f;').replace('new Vector3(.2f,.5f,-10)','new Vector3(.1f,.45f,-10)').replaceAll('1600,640','640,640').replaceAll('JieMaoSkinPreview.unity','MaoDingNativePreview.unity').replace('report.prefabs=4;','report.prefabs=1;').replace('Four skins, prefabs and 32 animation preview frames','MaoDing native skin, prefab and 32 animation preview frames');
fs.writeFileSync(project+'/Assets/Editor/JieMao/MaoDingNativeSkinBuilder.cs',editor);
fs.writeFileSync(doc+'/build-request.txt','maoding-native-v2-first');
let validator=root+'/Tools/Art/SpineValidation/Program.cs',cs=fs.readFileSync(validator,'utf8');
cs=cs.replace('foreach(string skin in new[]{\u0022maoding\u0022,\u0022yuyan\u0022,\u0022bailu\u0022,\u0022yehang\u0022})','foreach(string skin in (args.Length>2?args[2].Split(\u0027,\u0027):new[]{\u0022maoding\u0022,\u0022yuyan\u0022,\u0022bailu\u0022,\u0022yehang\u0022}))');
fs.writeFileSync(validator,cs);
await require(root+'/Tools/Art/patch-maoding-native-head.cjs')();
console.log(JSON.stringify({target:out,skins:1,bones:42,slots:21,newSlots:0,parts:parts.length}));
}
main().catch(e=>{console.error(e);process.exitCode=1;});