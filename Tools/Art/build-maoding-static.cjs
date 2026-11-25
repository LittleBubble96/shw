const fs=require('fs'),path=require('path'),crypto=require('crypto'),sharp=require('C:/Users/Administrator/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
const root='E:/xx/SHW',source=root+'/TEngine/UnityProject/Assets/AssetOther/Layer Lab/2D Characters-Cute Adventurers',doc=root+'/Doc/Art/JieMao/StaticAssembly/MaoDing-01';
const concept='C:/Users/Administrator/.codex/generated_images/01a1ca99-d6d7-7fa0-b9d4-698dcf294117/exec-ccd0cde9-d95e-47c1-80e6-e39ffe2c4f38.png';
const specs=[
{id:'A',name:'hood',w:85,h:80,label:'头发、护目镜、脸、护领'},
{id:'B',name:'body',w:62,h:55,label:'身体主块：上衣与下身外观'},
{id:'C',name:'leg',w:16,h:24,label:'单条腿脚，组合时使用两份'},
{id:'D',name:'back',w:50,h:101,label:'放松空手；原剑区域留透明'},
{id:'E',name:'basket',w:46,h:41,label:'另一只手；替代盾牌画面'},
{id:'F',name:'pelvis',w:47,h:38,label:'补形底片，站立时被遮挡'},
{id:'G',name:'body2',w:76,h:53,label:'倒地躯干备用图'},
{id:'H',name:'eye2',w:29,h:21,label:'舌头备用图'},
{id:'I',name:'shadow',w:90,h:17,label:'地面阴影'}
].map((s,i)=>({...s,col:i%3,row:Math.floor(i/3),left:i%3*512+(512-s.w*4)/2,top:Math.floor(i/3)*512+(512-s.h*4)/2}));
function write(file,data){if(!path.resolve(file).startsWith(path.resolve(doc)+path.sep))throw Error('Outside document output');fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,data);}
function srcFile(n){return source+'/Spine/redhood/'+(n==='shadow'?'':'skin_3/')+n+'.png';}
function esc(t){return t.replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;');}
function text(x,y,t,size=24,color='#2b3440',anchor='start'){return '<text x="'+x+'" y="'+y+'" font-family="Microsoft YaHei,Arial" font-size="'+size+'" text-anchor="'+anchor+'" fill="'+color+'">'+esc(t)+'</text>';}
function svg(w,h,body){return Buffer.from('<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'">'+body+'</svg>');}
function atlasRegions(){const result={};let current=null;for(const raw of fs.readFileSync(source+'/Export/redhood.atlas.txt','utf8').split(/\r?\n/)){const l=raw.trim();if(!l)continue;if(!l.includes(':')){current={name:l};result[l]=current;}else if(current){const [key,value]=l.split(':');current[key]=value;}}return result;}
const regions=atlasRegions();
async function rotationConvention(){const r=regions['skin_3/back'],[x,y,w,h]=r.bounds.split(',').map(Number),off=r.offsets.split(',').map(Number),base=await sharp(srcFile('back')).extract({left:off[0],top:off[3]-off[1]-h,width:w,height:h}).png().toBuffer();
const ref=await sharp(source+'/Export/redhood.png').extract({left:x,top:y,width:h,height:w}).ensureAlpha().raw().toBuffer();let best=Infinity,angle=90;
for(const a of [-90,90]){const buf=await sharp(base).rotate(a).ensureAlpha().raw().toBuffer();let sum=0,count=0;for(let i=0;i<buf.length;i+=4)if(buf[i+3]>250&&ref[i+3]>250){for(let k=0;k<3;k++)sum+=(buf[i+k]-ref[i+k])**2;count++;}const error=sum/Math.max(1,count);if(error<best){best=error;angle=a;}}
return {angle,error:best};}
async function packedAtlas(partsDir,scale=4){const angle=(await rotationConvention()).angle,layers=[];
for(const s of specs){const r=regions[s.name==='shadow'?'shadow':'skin_3/'+s.name],[x,y,w,h]=r.bounds.split(',').map(Number),off=r.offsets?r.offsets.split(',').map(Number):[0,0,s.w,s.h];
let p=await sharp(partsDir+'/'+s.name+'.png').resize(s.w*scale,s.h*scale).extract({left:off[0]*scale,top:(off[3]-off[1]-h)*scale,width:w*scale,height:h*scale}).png().toBuffer();
if(r.rotate==='90')p=await sharp(p).rotate(angle).png().toBuffer();layers.push({input:p,left:x*scale,top:y*scale});}
return sharp({create:{width:512*scale,height:512*scale,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite(layers).png().toBuffer();}
async function render(atlasPNG,polygons,saveFile,highlight=false){const im=await sharp(atlasPNG).ensureAlpha().raw().toBuffer({resolveWithObject:true}),TW=im.info.width,TH=im.info.height,W=768,H=768,S=6,CX=0,CY=52,buf=Buffer.alloc(W*H*4),owner=new Int16Array(W*H).fill(-1),tex=im.data;
for(let i=0;i<buf.length;i+=4){buf[i]=244;buf[i+1]=241;buf[i+2]=235;buf[i+3]=255;}
for(let pi=0;pi<polygons.length;pi++){const p=polygons[pi];for(let ti=0;ti<p.triangles.length;ti+=3){const ids=p.triangles.slice(ti,ti+3),v=ids.map(i=>[(p.vertices[i*2]-CX)*S+W/2,H/2-(p.vertices[i*2+1]-CY)*S]),uv=ids.map(i=>[p.uvs[i*2]*TW,p.uvs[i*2+1]*TH]),[a,b,c]=v,den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1]);if(Math.abs(den)<1e-9)continue;
const minX=Math.max(0,Math.floor(Math.min(...v.map(q=>q[0])))),maxX=Math.min(W-1,Math.ceil(Math.max(...v.map(q=>q[0])))),minY=Math.max(0,Math.floor(Math.min(...v.map(q=>q[1])))),maxY=Math.min(H-1,Math.ceil(Math.max(...v.map(q=>q[1]))));
for(let y=minY;y<=maxY;y++)for(let x=minX;x<=maxX;x++){const b0=((b[1]-c[1])*(x+.5-c[0])+(c[0]-b[0])*(y+.5-c[1]))/den,b1=((c[1]-a[1])*(x+.5-c[0])+(a[0]-c[0])*(y+.5-c[1]))/den,b2=1-b0-b1;if(b0<0||b1<0||b2<0)continue;
const tx=Math.max(0,Math.min(TW-1,Math.floor(uv[0][0]*b0+uv[1][0]*b1+uv[2][0]*b2))),ty=Math.max(0,Math.min(TH-1,Math.floor(uv[0][1]*b0+uv[1][1]*b1+uv[2][1]*b2))),i=(ty*TW+tx)*4,j=(y*W+x)*4,alpha=tex[i+3]/255;
if(alpha>.5)owner[y*W+x]=pi;for(let k=0;k<3;k++){const value=highlight&&p.slot==='pelvis'?[235,45,165][k]:tex[i+k];buf[j+k]=Math.round(value*alpha+buf[j+k]*(1-alpha));}
}}}
const visible={};for(const p of polygons)visible[p.slot]=0;for(const i of owner)if(i>=0)visible[polygons[i].slot]++;
const png=await sharp(buf,{raw:{width:W,height:H,channels:4}}).png().toBuffer();if(saveFile)write(saveFile,png);return {png,visible};}
async function prepare(){
fs.mkdirSync(doc+'/SourceParts',{recursive:true});fs.mkdirSync(doc+'/Source',{recursive:true});
fs.copyFileSync(concept,doc+'/Source/approved-style.png');
const layers=[];for(const s of specs){fs.copyFileSync(srcFile(s.name),doc+'/SourceParts/'+s.name+'.png');layers.push({input:await sharp(srcFile(s.name)).resize(s.w*4,s.h*4).png().toBuffer(),left:s.left,top:s.top});}
let labels=specs.map(s=>text(s.col*512+256,s.row*512+37,s.id+' '+s.name+' '+s.w+'x'+s.h,23,'#333','middle')).join('');
labels+='<g stroke="#aaa" stroke-width="1"><path d="M512 0V1536M1024 0V1536M0 512H1536M0 1024H1536"/></g>';
layers.push({input:svg(1536,1536,labels),left:0,top:0});
await sharp({create:{width:1536,height:1536,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite(layers).png().toFile(doc+'/Source/source-cut-template.png');
write(doc+'/part-layout.json',JSON.stringify({canvas:1536,scale:4,specs},null,2));
const layout=JSON.parse(fs.readFileSync(doc+'/source-layout.json','utf8')),atlas=await packedAtlas(doc+'/SourceParts');
write(doc+'/Source/source-atlas-rebuilt.png',atlas);
const standing=await render(atlas,layout.standing,doc+'/Source/source-standing.png'),down=await render(atlas,layout['down-reference'],doc+'/Source/source-down-reference.png');
await render(atlas,layout['down-reference'],doc+'/Source/source-down-pelvis-highlight.png',true);
const hash=file=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
write(doc+'/source-audit.json',JSON.stringify({sourceJSONHash:hash(source+'/Export/redhood.json'),sourceSpineHash:hash(source+'/Spine/redhood.spine'),standingVisiblePixels:standing.visible,downReferenceVisiblePixels:down.visible,rotation:await rotationConvention(),scope:'Read source poses for static registration only. No new animation, no Unity asset edits.'},null,2));
console.log(JSON.stringify({doc,standingVisiblePixels:standing.visible,downVisiblePixels:down.visible,template:doc+'/Source/source-cut-template.png'}));
}
async function parts(input){
fs.mkdirSync(doc+'/Parts',{recursive:true});fs.copyFileSync(input,doc+'/Source/painted-parts-sheet.png');
const m=await sharp(input).metadata();if(m.width!==m.height)throw Error('Expected square part sheet');const r=m.width/1536,audit=[];
function bounds(data,w,h,threshold=48){let x0=w,y0=h,x1=-1,y1=-1;for(let y=0;y<h;y++)for(let x=0;x<w;x++)if(data[(y*w+x)*4+3]>threshold){x0=Math.min(x0,x);y0=Math.min(y0,y);x1=Math.max(x1,x);y1=Math.max(y1,y);}if(x1<0)throw Error('Empty part');return {left:x0,top:y0,width:x1-x0+1,height:y1-y0+1};}
for(const s of specs){
if(s.name==='shadow'){await sharp(srcFile('shadow')).resize(s.w*4,s.h*4).png().toFile(doc+'/Parts/shadow.png');continue;}
const cell={left:Math.round((s.col*512+24)*r),top:Math.round((s.row*512+55)*r),width:Math.round(464*r),height:Math.round(440*r)};
const raw=await sharp(input).extract(cell).ensureAlpha().raw().toBuffer({resolveWithObject:true}),paintBounds=bounds(raw.data,raw.info.width,raw.info.height);
const srcRaw=await sharp(srcFile(s.name)).ensureAlpha().raw().toBuffer({resolveWithObject:true}),sourceBounds=bounds(srcRaw.data,srcRaw.info.width,srcRaw.info.height,32);
let target=sourceBounds;if(s.name==='back')target={left:8,top:69,width:25,height:25};if(s.name==='basket')target={left:12,top:7,width:30,height:27};
const registered=await sharp(raw.data,{raw:{width:raw.info.width,height:raw.info.height,channels:4}}).extract(paintBounds).resize(target.width*4,target.height*4,{fit:'fill'}).png().toBuffer();
const paint=await sharp({create:{width:s.w*4,height:s.h*4,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite([{input:registered,left:target.left*4,top:target.top*4}]).ensureAlpha().raw().toBuffer({resolveWithObject:true});
let mask=null;if(!['back','basket','hood'].includes(s.name))mask=await sharp(srcFile(s.name)).ensureAlpha().resize(s.w*4,s.h*4,{kernel:'cubic'}).extractChannel(3).raw().toBuffer();
let sourceAlpha=0,keptAlpha=0;for(let i=0,j=0;i<paint.data.length;i+=4,j++)if(mask){sourceAlpha+=mask[j];paint.data[i+3]=Math.round(paint.data[i+3]*mask[j]/255);keptAlpha+=paint.data[i+3];}
const png=await sharp(paint.data,{raw:{width:s.w*4,height:s.h*4,channels:4}}).png().toBuffer();write(doc+'/Parts/'+s.name+'.png',png);
audit.push({part:s.name,nativeCanvas:[s.w,s.h],productionCanvas:[s.w*4,s.h*4],sourceVisibleBounds:sourceBounds,generatedPaintBounds:paintBounds,registeredBounds:target,sourceAlphaClip:!!mask,coverage:mask?keptAlpha/sourceAlpha:null});
}
write(doc+'/parts-audit.json',JSON.stringify(audit,null,2));const atlas=await packedAtlas(doc+'/Parts');write(doc+'/maoding-static-atlas.png',atlas);
const layout=JSON.parse(fs.readFileSync(doc+'/source-layout.json','utf8')),rendered=await render(atlas,layout.standing,doc+'/maoding-assembled.png');
write(doc+'/assembly-audit.json',JSON.stringify({geometry:'Exact original skin_3 standing pose',attachmentPositionsChanged:false,meshVerticesChanged:false,weightsChanged:false,animationsEdited:false,artworkRegistration:'Generated cutout silhouettes registered to original native canvases. Empty-hand artwork placed at original weapon-grip/forearm area inside original canvases.',visiblePixels:rendered.visible},null,2));console.log(JSON.stringify(audit));}
async function replaceHand(input,relaxed=false){
const otherParts=Object.fromEntries(fs.readdirSync(doc+'/Parts').filter(n=>n.endsWith('.png')&&n!=='back.png').map(n=>[n,crypto.createHash('sha256').update(fs.readFileSync(doc+'/Parts/'+n)).digest('hex')]));
if(relaxed&&!fs.existsSync(doc+'/Source/back-before-relaxed.png'))fs.copyFileSync(doc+'/Parts/back.png',doc+'/Source/back-before-relaxed.png');
fs.copyFileSync(input,doc+'/Source/'+(relaxed?'relaxed-back-hand.png':'refined-back-hand.png'));
const raw=await sharp(input).ensureAlpha().raw().toBuffer({resolveWithObject:true});let x0=raw.info.width,y0=raw.info.height,x1=-1,y1=-1;
for(let y=0;y<raw.info.height;y++)for(let x=0;x<raw.info.width;x++)if(raw.data[(y*raw.info.width+x)*4+3]>48){x0=Math.min(x0,x);y0=Math.min(y0,y);x1=Math.max(x1,x);y1=Math.max(y1,y);}
const target=relaxed?{left:6,top:69,width:22,height:24}:{left:5,top:69,width:26,height:21};
const glove=await sharp(input).extract({left:x0,top:y0,width:x1-x0+1,height:y1-y0+1}).resize(target.width*4,target.height*4,{fit:'fill'}).png().toBuffer();
await sharp({create:{width:200,height:404,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite([{input:glove,left:target.left*4,top:target.top*4}]).png().toFile(doc+'/Parts/back.png');
const audit=JSON.parse(fs.readFileSync(doc+'/parts-audit.json','utf8')),item=audit.find(a=>a.part==='back');item.registeredBounds=target;item.refinement=relaxed?'Relaxed empty glove with fingers resting downward and a short cuff. Original attachment canvas and binding retained.':'Closed gloved hand with short upper-left cuff, no long sleeve. Registered to original gripping hand area.';
write(doc+'/parts-audit.json',JSON.stringify(audit,null,2));
const atlas=await packedAtlas(doc+'/Parts');write(doc+'/maoding-static-atlas.png',atlas);
const layout=JSON.parse(fs.readFileSync(doc+'/source-layout.json','utf8')),result=await render(atlas,layout.standing,doc+'/maoding-assembled.png'),report=JSON.parse(fs.readFileSync(doc+'/assembly-audit.json','utf8'));report.visiblePixels=result.visible;report.otherPartsUnchanged=Object.entries(otherParts).every(([n,h])=>crypto.createHash('sha256').update(fs.readFileSync(doc+'/Parts/'+n)).digest('hex')===h);if(!report.otherPartsUnchanged)throw Error('Unrelated part changed');if(relaxed)report.rightHandPose='relaxed empty hand';write(doc+'/assembly-audit.json',JSON.stringify(report,null,2));console.log(JSON.stringify({refined:'back',target,visiblePixels:result.visible}));
}
async function board(){
const layers=[],W=1800,H=1370,split=1110;
let top=text(48,58,'铆钉｜按士兵原型拆分的静态组合',36)+text(48,100,'左侧为实际切图；右侧完整角色由同一批 PNG 按原包站姿坐标合成。',23,'#596575');
for(const s of specs){const cw=350,ch=380,x=40+s.col*350,y=150+s.row*380,sw=s.w*3,sh=s.h*3;
top+='<rect x="'+x+'" y="'+y+'" width="'+cw+'" height="'+ch+'" rx="12" fill="#fff" stroke="#d5d8dd"/>';
top+=text(x+16,y+31,s.id+'  '+s.name+'  '+s.w+'×'+s.h,22)+text(x+16,y+59,s.label,18,'#5c6877');
top+='<rect x="'+(x+cw/2-sw/2)+'" y="'+(y+76+(290-sh)/2)+'" width="'+sw+'" height="'+sh+'" fill="none" stroke="#c7cdd5" stroke-dasharray="4 4"/>';
layers.push({input:await sharp(doc+'/Parts/'+s.name+'.png').resize(sw,sh).png().toBuffer(),left:Math.round(x+cw/2-sw/2),top:Math.round(y+76+(290-sh)/2)});
}
top+='<path d="M1110 145V1300" stroke="#c9cdd2" stroke-width="2"/>'+text(1450,180,'实际静态组合',30,'#25354a','middle');
layers.push({input:await sharp(doc+'/maoding-assembled.png').resize(650,650).png().toBuffer(),left:1125,top:205});
top+=text(1155,915,'常态：A 头护领＋B 身体＋C 两份腿脚',22)+text(1155,956,'D／E 使用原手部附件位置，武器留空',22)+text(1155,997,'F pelvis 被 B body 遮挡，不当裤装画',22)+text(1155,1038,'G body2、H eye2 为备用，不入站姿',22)+text(1155,1108,'仅静态 PNG｜未改骨架、权重或动画',22,'#a65a22');
top+=text(48,1338,'尺寸标签为原始像素；独立切图统一按 4 倍分辨率输出，组合沿用原始附件坐标。',23,'#596575');
layers.unshift({input:svg(W,H,top),left:0,top:0});
await sharp({create:{width:W,height:H,channels:4,background:'#f4f1eb'}}).composite(layers).png().toFile(doc+'/maoding-parts-and-assembly.png');
const compare=[],CW=1800,CH=1200;let labels=text(40,48,'士兵原部件 → 铆钉对应切图',30);
for(const s of specs){const x=s.col*600,y=70+s.row*370,k=2.8,w=Math.round(s.w*k),h=Math.round(s.h*k);labels+=text(x+300,y+28,s.id+' '+s.name+' '+s.w+'×'+s.h,23,'#26354b','middle')+text(x+150,y+57,'原部件',18,'#626e7d','middle')+text(x+450,y+57,'铆钉',18,'#626e7d','middle');for(const [file,cx] of [[doc+'/SourceParts/'+s.name+'.png',x+150],[doc+'/Parts/'+s.name+'.png',x+450]])compare.push({input:await sharp(file).resize(w,h).png().toBuffer(),left:Math.round(cx-w/2),top:Math.round(y+73+(285-h)/2)});}
compare.unshift({input:svg(CW,CH,labels),left:0,top:0});await sharp({create:{width:CW,height:CH,channels:4,background:'#f4f1eb'}}).composite(compare).png().toFile(doc+'/source-to-maoding-parts.png');
const before=JSON.parse(fs.readFileSync(doc+'/source-audit.json','utf8')),hash=f=>crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex');
if(before.sourceJSONHash!==hash(source+'/Export/redhood.json')||before.sourceSpineHash!==hash(source+'/Spine/redhood.spine'))throw Error('Source changed');
write(doc+'/README.md','# 铆钉静态拆分与组合 01\n\n只制作静态 PNG，不导入 Unity，不修改骨架、网格、权重或动画。\n\n- maoding-parts-and-assembly.png：实际切图与由同一组切图合成的完整站姿。\n- source-to-maoding-parts.png：士兵原部件与铆钉部件逐项对应。\n- maoding-assembled.png：完整站姿。\n- Parts：固定原始画布的四倍分辨率独立 PNG。\n- Source：原图模板、绘图源文件、原包站姿与单张 down 参考。\n- source-audit.json：原图 hashes 与 pelvis 遮挡统计。\n- assembly-audit.json：未修改附件位置、网格、权重、动画的记录。\n\npelvis 是被 body 遮挡的补形底片，常态衣裤画面由 body 与两份 leg 承担。hood 包含头部与护领。back 保留原握持手位置、移除剑；basket 在原盾牌附件画布内安排另一只手。body2 与 eye2（舌头）单列备用。\n\n绘图使用内置 imagegen；提示词及各部件输出尺寸见 prompts.json、part-layout.json。\n');
console.log(JSON.stringify({board:doc+'/maoding-parts-and-assembly.png',mapping:doc+'/source-to-maoding-parts.png',assembled:doc+'/maoding-assembled.png'}));}
(async()=>{if(process.argv[2]==='prepare')await prepare();else if(process.argv[2]==='parts')await parts(process.argv[3]);else if(process.argv[2]==='hand')await replaceHand(process.argv[3]);else if(process.argv[2]==='relax-hand')await replaceHand(process.argv[3],true);else if(process.argv[2]==='board')await board();else throw Error('prepare / parts image.png / board');})().catch(e=>{console.error(e);process.exitCode=1;});

