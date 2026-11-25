const EDITOR_CODE=require('fs').readFileSync('E:/xx/SHW/Tools/Art/JieMaoSkinBuilder.cs.txt','utf8');
const RUNTIME_CODE=require('fs').readFileSync('E:/xx/SHW/Tools/Art/JieMaoPreviewDriver.cs.txt','utf8');
const fs=require('fs'); const path=require('path');
const sharp=require('C:/Users/Administrator/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
const workspace='E:/xx/SHW';
const project=path.join(workspace,'TEngine/UnityProject');
const target=path.join(project,'Assets/AssetRaw/Actor/JieMao');
const doc=path.join(workspace,'Doc/Art/JieMao');
const generated='C:/Users/Administrator/.codex/generated_images/01a1ca99-d6d7-7fa0-b9d4-698dcf294117';
const sourceRoot=path.join(project,'Assets/AssetOther/Layer Lab/2D Characters-Cute Adventurers');
const roles=[
{id:'maoding',name:'铆钉',gender:'male',file:'exec-c5358b33-dbc3-4ff5-b06d-bed4ebf7e2ec.png'},
{id:'yuyan',name:'雨燕',gender:'female',file:'exec-27019e43-44d4-4f08-aec0-41bfdaf7bb28.png'},
{id:'bailu',name:'白鹭',gender:'female',file:'exec-29fbe3fd-894c-4efa-9422-7c0315ba2bb0.png'},
{id:'yehang',name:'夜航',gender:'male',file:'exec-dade1a84-a0fd-4ebf-a1e7-4e3fdf12cda3.png'}];
const specs=[
{name:'head',col:0,row:0,w:304,h:272},
{name:'head_dead',col:1,row:0,w:304,h:272},
{name:'torso',col:0,row:1,w:176,h:136},
{name:'arm',col:1,row:1,w:56,h:96},
{name:'pelvis',col:0,row:2,w:144,h:56},
{name:'leg',col:1,row:2,w:64,h:96}];
const clone=x=>JSON.parse(JSON.stringify(x));
async function main(){
  for(const dir of [target,doc,path.join(doc,'Source'),path.join(target,'Parts')]) fs.mkdirSync(dir,{recursive:true});
  const parts=[]; const manifest=[];
  for(const role of roles) {
    const input=path.join(generated,role.file);
    fs.copyFileSync(input,path.join(doc,'Source',role.id+'-parts-source.png'));
    fs.mkdirSync(path.join(target,'Parts',role.id),{recursive:true});
    const meta=await sharp(input).metadata();
    for(const spec of specs) {
      const cell={left:Math.round(meta.width*spec.col/2),top:Math.round(meta.height*spec.row/3),width:Math.round(meta.width/2),height:Math.round(meta.height/3)};
      const raw=await sharp(input).extract(cell).ensureAlpha().raw().toBuffer({resolveWithObject:true});
      let minX=raw.info.width,minY=raw.info.height,maxX=-1,maxY=-1;
      for(let y=0;y<raw.info.height;y++) for(let x=0;x<raw.info.width;x++){
        const i=(y*raw.info.width+x)*4,a=raw.data[i+3];
        raw.data[i+3]=a<60?0:a>=230?255:Math.round((a-60)*255/170);
        if(raw.data[i+3]>100){minX=Math.min(minX,x);maxX=Math.max(maxX,x);minY=Math.min(minY,y);maxY=Math.max(maxY,y);}
      }
      if(maxX<minX) throw new Error('Empty generated attachment '+role.id+'/'+spec.name);
      minX=Math.max(0,minX-2);minY=Math.max(0,minY-2);maxX=Math.min(raw.info.width-1,maxX+2);maxY=Math.min(raw.info.height-1,maxY+2);
      const png=await sharp(raw.data,{raw:{width:raw.info.width,height:raw.info.height,channels:4}})
        .extract({left:minX,top:minY,width:maxX-minX+1,height:maxY-minY+1})
        .resize(spec.w,spec.h,{fit:'fill'}).png().toBuffer();
      fs.writeFileSync(path.join(target,'Parts',role.id,spec.name+'.png'),png);
      parts.push({name:role.id+'/'+spec.name,w:spec.w,h:spec.h,png});
      manifest.push({role:role.id,part:spec.name,source:role.file,cell,trim:[minX,minY,maxX-minX+1,maxY-minY+1],packedSize:[spec.w,spec.h]});
    }
  }
  const shadowPath=path.join(sourceRoot,'Spine/redhood/shadow.png');
  const shadow=await sharp(shadowPath).png().toBuffer(); const sm=await sharp(shadow).metadata();
  fs.writeFileSync(path.join(target,'Parts/shadow.png'),shadow);
  parts.push({name:'shadow',w:sm.width,h:sm.height,png:shadow});
  let x=4,y=4,rowH=0; const atlasW=2048,atlasH=1024,overlays=[];
  let atlas='jiemao.png\nsize: '+atlasW+','+atlasH+'\nformat: RGBA8888\nfilter: Linear,Linear\nrepeat: none\npma: false\n';
  for(const part of parts){
    if(x+part.w+4>atlasW){x=4;y+=rowH+8;rowH=0;}
    if(y+part.h+4>atlasH)throw new Error('Atlas overflow');
    overlays.push({input:part.png,left:x,top:y});
    atlas+=part.name+'\n  rotate: false\n  xy: '+x+', '+y+'\n  size: '+part.w+', '+part.h+'\n  orig: '+part.w+', '+part.h+'\n  offset: 0, 0\n  index: -1\n';
    x+=part.w+8;rowH=Math.max(rowH,part.h);
  }
  await sharp({create:{width:atlasW,height:atlasH,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite(overlays).png().toFile(path.join(target,'jiemao.png'));
  fs.writeFileSync(path.join(target,'jiemao.atlas.txt'),atlas);
  const data=JSON.parse(fs.readFileSync(path.join(sourceRoot,'Export/redhood.json'),'utf8'));
  const oldSkin=data.skins.find(s=>s.name==='skin_0');
  const originalBones=clone(data.bones),originalAnimations=clone(data.animations);
  data.skeleton.hash='jie-mao-q-skins-v1'; data.skeleton.images='./Parts/';delete data.skeleton.audio;
  data.skeleton.x=-50;data.skeleton.y=-10;data.skeleton.width=100;data.skeleton.height=125;
  data.slots.push(
    {name:'jm_arm_back',bone:'neck_bone',attachment:'arm'},
    {name:'jm_torso',bone:'neck_bone',attachment:'torso'},
    {name:'jm_head',bone:'hood_bone',attachment:'head'},
    {name:'jm_arm_front',bone:'neck_bone',attachment:'arm'});
  const region=(p,w,h,x=0,y=0,rotation=0)=>({path:p,width:w,height:h,x,y,rotation});
  data.skins=roles.map(role=>{
    const attachments={
      shadow:clone(oldSkin.attachments.shadow),
      leg:clone(oldSkin.attachments.leg),
      leg2:clone(oldSkin.attachments.leg2),
      pelvis:{pelvis:region(role.id+'/pelvis',36,14,0,1)},
      jm_arm_back:{arm:region(role.id+'/arm',14,24,22,-12)},
      jm_torso:{torso:region(role.id+'/torso',44,34,0,-10)},
      jm_head:{
        head:region(role.id+'/head',76,68,35,0,-87.33697),
        head_dead:region(role.id+'/head_dead',76,68,35,0,-87.33697)},
      jm_arm_front:{arm:region(role.id+'/arm',14,24,-21,-12,0)}
    };
    attachments.jm_arm_back.arm.scaleX=-1;
    for(const slot of ['leg','leg2']) for(const a of Object.values(attachments[slot])) a.path=role.id+'/leg';
    return {name:role.id,attachments};
  });
  for(const [name,anim] of Object.entries(data.animations)){
    anim.slots??={};
    anim.slots.jm_head={attachment:[{name:name==='die'||name==='die2'||name==='down'?'head_dead':'head'}]};
  }
  if(JSON.stringify(data.bones)!==JSON.stringify(originalBones))throw new Error('Skeleton bone data changed');
  for(const [name,old] of Object.entries(originalAnimations)){
    if(JSON.stringify(old.bones)!==JSON.stringify(data.animations[name].bones))throw new Error('Source bone animation changed: '+name);
  }
  fs.writeFileSync(path.join(target,'jiemao.json'),JSON.stringify(data));
  fs.writeFileSync(path.join(doc,'attachment-manifest.json'),JSON.stringify({revision:'q-skins-v1',roles,atlas:[atlasW,atlasH],parts:manifest},null,2));
  fs.copyFileSync(path.join(generated,'exec-4bf35d3f-0e69-4bed-97f2-22fb425c4f71.png'),path.join(doc,'approved-q-lineup.png'));
  fs.mkdirSync(path.join(project,'Assets/Editor/JieMao'),{recursive:true});
  fs.writeFileSync(path.join(project,'Assets/Editor/JieMao/JieMaoSkinBuilder.cs'),EDITOR_CODE);
  fs.writeFileSync(path.join(target,'JieMaoPreviewDriver.cs'),RUNTIME_CODE);
  fs.writeFileSync(path.join(doc,'build-request.txt'),'q-skins-v1');
  fs.writeFileSync(path.join(doc,'README.md'),[
    '# 界锚局：四名干员 Spine 换肤 V1','',
    '- 铆钉 maoding（男）、雨燕 yuyan（女）、白鹭 bailu（女）、夜航 yehang（男）。',
    '- 角色沿用 Layer Lab redhood 的 42 根骨骼和原始骨骼动画；武器、篮子、尾巴不在新皮肤内。',
    '- 新增头部、躯干、前后手臂显示槽，头部采用完整脸部贴图；死亡/倒地动画切换闭眼贴图。',
    '- 腿部沿用原始加权网格；头部、躯干和手臂使用区域附件。这是第一版可测试绑定，头发目前随头部整体运动。',
    '- 原始 Layer Lab 文件完整保留，新资源位置：Assets/AssetRaw/Actor/JieMao。',
    '- jiema​o.json 为新的导出骨骼数据，可导入相同版本 Spine 继续编辑；没有直接修改原 .spine 二进制工程。'.replace('jiema​o','jiemao'),
    '',
    '## Unity 预览','',
    '导入完成后自动生成 4 个预制体和 JieMaoSkinPreview.unity。也可使用菜单 Tools > JieMao > Rebuild Four Operative Skins。',
    '打开预览场景后进入 Play，空格依次切换 idle/run/die/die2，R 返回 idle。正式游戏中可移除 JieMaoPreviewDriver。',
    'Unity 构建与逐帧采样结果见 unity-build-status.json；尚无该文件时不要把数据生成视为动画验证通过。',
    '',
    '## 美术来源','',
    '使用内置 imagegen，根据已确认的 Q 版四人稿分别生成每人六格透明拆件图：常态头、闭眼头、躯干、单臂、腰部、单腿含靴。',
    '提示方向：两头身、粗描边、大色块，保持干员性别、发型、灰蓝/象牙白/深灰制服与橙色识别元素；无武器；透明背景。',
    'Source 文件夹保留生成原图，attachment-manifest.json 记录裁切和图集尺寸。'
  ].join('\n'));
  console.log(JSON.stringify({target,skins:data.skins.map(s=>s.name),bones:data.bones.length,slots:data.slots.length,animations:Object.keys(data.animations),attachments:parts.length,atlas:[atlasW,atlasH]}));
}
main().catch(e=>{console.error(e);process.exitCode=1;});
