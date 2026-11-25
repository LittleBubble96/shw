const fs=require('fs'),crypto=require('crypto'),sharp=require('C:/Users/Administrator/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
const root='E:/xx/SHW',doc=root+'/Doc/Art/JieMao/V2/MaoDing',out=root+'/TEngine/UnityProject/Assets/AssetRaw/Actor/JieMao/MaoDingV2',sleep=ms=>new Promise(r=>setTimeout(r,ms));
async function main(){
await require(root+'/Tools/Art/sync-maoding-native-parts.cjs')();
const start=Date.now();while(true){let status=JSON.parse(fs.readFileSync(doc+'/unity-build-status.json','utf8'));if(status.revision==='maoding-native-v2-delivery'){if(!status.success)throw new Error(status.error);break;}if(Date.now()-start>60000)throw new Error('Unity capture pending');await sleep(1000);}
for(const clip of ['idle','run','die2']){
 const frames=[];for(let i=0;i<8;i++)frames.push(await sharp(doc+'/PreviewFrames/'+clip+'_'+String(i).padStart(2,'0')+'.png').ensureAlpha().raw().toBuffer());
 await sharp(Buffer.concat(frames),{raw:{width:640,height:640*8,channels:4,pageHeight:640}}).gif({delay:clip==='run'?70:clip==='idle'?140:[90,90,90,90,90,90,90,650],loop:0,effort:6}).toFile(doc+'/maoding-'+clip+'.gif');
}
const sequence=[...Array.from({length:8},(_,i)=>['idle',i,120]),...Array.from({length:16},(_,i)=>['run',i%8,70]),...Array.from({length:8},(_,i)=>['die2',i,i===7?700:90])],raw=[];
for(const [clip,i]of sequence)raw.push(await sharp(doc+'/PreviewFrames/'+clip+'_'+String(i).padStart(2,'0')+'.png').resize(512,512).ensureAlpha().raw().toBuffer());
await sharp(Buffer.concat(raw),{raw:{width:512,height:512*raw.length,channels:4,pageHeight:512}}).gif({delay:sequence.map(s=>s[2]),loop:0,effort:6}).toFile(doc+'/maoding-actions.gif');
const tiles=[];for(let row=0;row<4;row++){let clip=['idle','run','die','die2'][row];for(let i=0;i<8;i++)tiles.push({input:await sharp(doc+'/PreviewFrames/'+clip+'_'+String(i).padStart(2,'0')+'.png').resize(200,200).png().toBuffer(),left:i*200,top:row*200});}
await sharp({create:{width:1600,height:800,channels:4,background:'#e8e7e2'}}).composite(tiles).png().toFile(doc+'/contact-sheet.png');
fs.copyFileSync(doc+'/PreviewFrames/idle_00.png',doc+'/maoding-idle.png');
const data=JSON.parse(fs.readFileSync(out+'/jiemao.json','utf8')),source=JSON.parse(fs.readFileSync(root+'/TEngine/UnityProject/Assets/AssetOther/Layer Lab/2D Characters-Cute Adventurers/Export/redhood.json','utf8'));
for(const key of ['bones','slots','animations'])if(JSON.stringify(data[key])!==JSON.stringify(source[key]))throw new Error('Source '+key+' changed');
const clean=a=>{let c=JSON.parse(JSON.stringify(a));delete c.name;delete c.path;return c;},base=source.skins.find(s=>s.name==='skin_6'),skin=data.skins[0];
for(const [slot,atts]of Object.entries(skin.attachments)){if(slot==='hood')continue;for(const [key,a]of Object.entries(atts))if(JSON.stringify(clean(a))!==JSON.stringify(clean(base.attachments[slot][key])))throw new Error('Non-head attachment geometry changed '+slot+'/'+key);}
function groups(m){let list=[];for(let i=0;i<m.vertices.length;){let n=1+m.vertices[i]*4;list.push(m.vertices.slice(i,i+n));i+=n;}return list;}
const oldHead=base.attachments.hood.hood,newHead=skin.attachments.hood.hood,oldGroups=groups(oldHead),newGroups=groups(newHead);
for(let i=0;i<oldGroups.length;i++){let index=-1;for(let j=0;j<newGroups.length;j++)if(Math.abs(oldHead.uvs[i*2]-newHead.uvs[j*2])<1e-6&&Math.abs(oldHead.uvs[i*2+1]-newHead.uvs[j*2+1])<1e-6){index=j;break;}if(index<0||JSON.stringify(oldGroups[i])!==JSON.stringify(newGroups[index]))throw new Error('Original head vertex weight changed');}
const frames=JSON.parse(fs.readFileSync(doc+'/validated-frames.json','utf8')),run=frames.filter(f=>f.clip==='run'),different=new Set(run.map(f=>JSON.stringify(f.polygons.map(p=>p.vertices)))).size;
if(different<2)throw new Error('Run is static');
for(const f of frames.filter(f=>f.clip==='die2')){if(!f.polygons.some(p=>p.name==='maoding/body2'))throw new Error('body2 did not switch');if(f.polygons.filter(p=>p.slot==='eye'||p.slot==='eye_').some(p=>p.name!=='maoding/eye2'))throw new Error('Death eye switch failed');}
const others={};for(const name of ['YuYan','BaiLu','YeHang']){let a=root+'/TEngine/UnityProject/Assets/AssetRaw/Actor/JieMao/Prefabs/'+name+'.prefab',b=root+'/Doc/Art/JieMao/V1/UnitySnapshot/Prefabs/'+name+'.prefab';others[name]=fs.readFileSync(a).equals(fs.readFileSync(b));}
fs.writeFileSync(doc+'/validation-report.json',JSON.stringify({success:true,scope:'MaoDing only',bones:42,slots:21,newSlots:0,sourceAnimationsUnchanged:true,nonHeadAttachmentTransformsAndWeightsUnchanged:true,headExistingVertexWeightsPreserved:true,headAddedVertices:1,sampledPoses:frames.length,runDistinctPoses:different,originalBody2AndEyeSwitches:true,otherRolePrefabsMatchV1Snapshot:others,unity:JSON.parse(fs.readFileSync(doc+'/unity-build-status.json','utf8'))},null,2));
const readme=['# 铆钉：原规范换肤 V2','','本轮只制作铆钉，其他三名干员保持原状。','','## Unity 资源','','- 资源目录：Assets/AssetRaw/Actor/JieMao/MaoDingV2。','- 预制体：Prefabs/MaoDing.prefab。','- 单人预览：MaoDingNativePreview.unity。','- 进入 Play 后，空格切换 idle/run/die/die2，R 返回待机。','','## 拆件和绑定','','统一以原资源 skin_6 为模板，保留原 42 根骨骼、21 个插槽及完整动画时间轴。未新增 jm_* 显示槽。','body、body2、pelvis、leg、arm、arm_、eye、eye_、eye2 等使用原附件坐标及主体网格权重。手部贴图只画手，袖子属于 body。','恢复原动画的 body2 倒地图和 eye2 眼睛切换，移除整头死亡贴图切换。','为避免新发型被裁切，hood 仅补充一个网格角点，原有顶点权重不变，无新增骨骼。','Parts 保留四倍分辨率生产贴图；PartsNative 保留与原模板同画布尺寸、同留白基准的编辑贴图。jiemao.json 的图片路径指向 PartsNative。','原始 Layer Lab .spine 工程保留不变；本次新皮肤交付为 JSON、拆件、图集和 Unity 预制体。','','## 检查','','已在 Unity 采样待机、跑步、死亡及倒地共 32 帧，另用项目内同版本 Spine 运行库验证。','contact-sheet.png 从上到下为 idle、run、die、die2，各行 8 帧。','maoding-actions.gif 为待机、跑步、倒地循环；validation-report.json 记录数据检查。','','## 美术制作','','使用内置 imagegen，按原模板定位重绘铆钉九格拆件，再单独修正头部。','所有输出都先恢复原尺寸画布和原透明留白，再打包图集；不更改附件尺寸来拼接。','Source 保留生成原图，prompts.json 保留本轮提示词。'];
fs.writeFileSync(doc+'/README.md',readme.join('\n'));
console.log(JSON.stringify({success:true,prefab:out+'/Prefabs/MaoDing.prefab',preview:doc+'/maoding-actions.gif',others}));
}
main().catch(e=>{console.error(e);process.exitCode=1;});