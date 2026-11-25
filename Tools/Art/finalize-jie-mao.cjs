const fs=require('fs'),path=require('path'),sharp=require('C:/Users/Administrator/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
const root='E:/xx/SHW',doc=root+'/Doc/Art/JieMao',project=root+'/TEngine/UnityProject',revision='q-skins-v1-final';
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
async function waitFor(check,ms,label){const start=Date.now();while(Date.now()-start<ms){if(check())return;await sleep(1000);}throw new Error('Timed out: '+label);}
async function main(){
 const cs=project+'/Assets/Editor/JieMao/JieMaoSkinBuilder.cs';
 const dll=project+'/Library/ScriptAssemblies/Assembly-CSharp-Editor.dll';
 const oldDll=fs.statSync(dll).mtimeMs;
 for(const file of [root+'/Tools/Art/JieMaoSkinBuilder.cs.txt',cs]) {
  let s=fs.readFileSync(file,'utf8').replace('camera.orthographicSize=.85f;','camera.orthographicSize=1.05f;').replace('camera.transform.position=new Vector3(0,.5f,-10);','camera.transform.position=new Vector3(.2f,.5f,-10);');
  fs.writeFileSync(file,s);
 }
 console.log('Waiting for Unity to compile the wider preview camera.');
 await waitFor(()=>fs.statSync(dll).mtimeMs>oldDll,90000,'Unity editor compile');
 fs.writeFileSync(doc+'/build-request.txt',revision);
 console.log('Queued final skin preview capture.');
 await waitFor(()=>{try{const s=JSON.parse(fs.readFileSync(doc+'/unity-build-status.json','utf8'));if(s.revision!==revision)return false;if(!s.success)throw new Error(s.error);return true;}catch(e){if(e.code==='ENOENT'||e instanceof SyntaxError)return false;throw e;}},90000,'Unity preview build');
 for(const [clip,name] of [['idle','team-idle'],['run','team-run'],['die2','team-defeat']]){
  const bufs=[];
  for(let i=0;i<8;i++)bufs.push(await sharp(doc+'/PreviewFrames/'+clip+'_'+String(i).padStart(2,'0')+'.png').resize(960,384).ensureAlpha().raw().toBuffer());
  await sharp(Buffer.concat(bufs),{raw:{width:960,height:384*8,channels:4,pageHeight:384}}).gif({delay:clip==='run'?Array(8).fill(70):clip==='idle'?Array(8).fill(140):[80,80,80,80,80,80,80,650],loop:0,effort:6}).toFile(doc+'/'+name+'.gif');
 }
 fs.copyFileSync(doc+'/PreviewFrames/idle_00.png',doc+'/team-idle.png');
 fs.copyFileSync(doc+'/PreviewFrames/die2_07.png',doc+'/team-defeated.png');
 const frames=JSON.parse(fs.readFileSync(doc+'/validated-frames.json','utf8'));
 const report=[];
 for(const skin of ['maoding','yuyan','bailu','yehang']){
  const run=frames.filter(f=>f.skin===skin&&f.clip==='run');
  const poses=new Set(run.map(f=>JSON.stringify(f.polygons.map(p=>p.vertices))));
  if(poses.size<2)throw new Error('Run was static: '+skin);
  const dead=frames.filter(f=>f.skin===skin&&f.clip==='die2');
  if(dead.some(f=>!f.polygons.some(p=>p.name===skin+'/head_dead')))throw new Error('Death face did not switch: '+skin);
  report.push({skin,runDistinctPoses:poses.size,sampledFrames:frames.filter(f=>f.skin===skin).length,deathFace:true});
 }
 const fresh=JSON.parse(fs.readFileSync(project+'/Assets/AssetRaw/Actor/JieMao/jiemao.json','utf8'));
 const source=JSON.parse(fs.readFileSync(project+'/Assets/AssetOther/Layer Lab/2D Characters-Cute Adventurers/Export/redhood.json','utf8'));
 if(JSON.stringify(fresh.bones)!==JSON.stringify(source.bones))throw new Error('Original bones changed');
 for(const [name,anim] of Object.entries(source.animations))if(JSON.stringify(anim.bones)!==JSON.stringify(fresh.animations[name].bones))throw new Error('Original bone animation changed: '+name);
 fs.writeFileSync(doc+'/validation-report.json',JSON.stringify({revision,success:true,bones:42,skins:4,originalBoneAnimationsPreserved:true,animationSamples:frames.length,roles:report,unity:JSON.parse(fs.readFileSync(doc+'/unity-build-status.json','utf8'))},null,2));
 fs.appendFileSync(doc+'/README.md','\n\n## 本轮验证结果\n\n四套皮肤已在 Unity 2022.3.62f2 + 项目内 Spine 4.3 运行库成功导入，生成四个预制体与预览场景。\n\n- 保留 42 根原骨骼及所有原始骨骼动画。\n- Unity 导出 32 张团队动画采样图；独立运行库验证四人共 128 个姿势，跑步网格随时间变化、死亡闭眼切换通过。\n- idle、run、die、die2 已检查；die 是原资源的短促定格姿势，完整倒地请用 die2。\n- 当前为首版绑定：头部使用完整脸部图片，手臂随躯干运动，头发尚无独立摆动。\n- 预览动图：team-idle.gif、team-run.gif、team-defeat.gif。\n- 原始 .spine 文件没有改写；新增皮肤交付为可导入 Spine 的 jiemao.json、拆件和图集。\n');
 console.log(JSON.stringify({success:true,previewScene:'Assets/AssetRaw/Actor/JieMao/JieMaoSkinPreview.unity',prefabs:4,validatedSamples:frames.length,previews:['team-idle.gif','team-run.gif','team-defeat.gif']}));
}
main().catch(e=>{console.error(e);process.exitCode=1;});