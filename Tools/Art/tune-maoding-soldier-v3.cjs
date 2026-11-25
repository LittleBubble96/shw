const fs=require('fs'),path=require('path');
const root='E:/xx/SHW',asset=root+'/TEngine/UnityProject/Assets/AssetRaw/Actor/JieMao',out=asset+'/MaoDingV3',doc=root+'/Doc/Art/JieMao/V3/MaoDing';
const src=JSON.parse(fs.readFileSync(root+'/TEngine/UnityProject/Assets/AssetOther/Layer Lab/2D Characters-Cute Adventurers/Export/redhood.json','utf8'));
const data=JSON.parse(fs.readFileSync(out+'/jiemao.json','utf8')),knight=src.skins.find(s=>s.name==='skin_3'),human=src.skins.find(s=>s.name==='skin_6'),clone=x=>JSON.parse(JSON.stringify(x));
const worlds=[],byName={};
for(const b of src.bones){
const r=(b.rotation||0)*Math.PI/180,sx=b.scaleX??1,sy=b.scaleY??1,rx=r+(b.shearX||0)*Math.PI/180,ry=r+(90+(b.shearY||0))*Math.PI/180;
const l={a:Math.cos(rx)*sx,b:Math.cos(ry)*sy,c:Math.sin(rx)*sx,d:Math.sin(ry)*sy,x:b.x||0,y:b.y||0},p=byName[b.parent];
const w=p?{a:p.a*l.a+p.b*l.c,b:p.a*l.b+p.b*l.d,c:p.c*l.a+p.d*l.c,d:p.c*l.b+p.d*l.d,x:p.a*l.x+p.b*l.y+p.x,y:p.c*l.x+p.d*l.y+p.y}:l;
worlds.push(w);byName[b.name]=w;
}
function inverse(b,x,y){const det=b.a*b.d-b.b*b.c;return [(b.d*(x-b.x)-b.b*(y-b.y))/det,(-b.c*(x-b.x)+b.a*(y-b.y))/det];}
function transformMesh(original,sy,ty){
const a=clone(original);
for(let i=0;i<a.vertices.length;){const n=a.vertices[i++];for(let k=0;k<n;k++){const bi=a.vertices[i],x=a.vertices[i+1],y=a.vertices[i+2],b=worlds[bi],wx=b.a*x+b.b*y+b.x,wy=b.c*x+b.d*y+b.y;const q=inverse(b,wx,wy*sy+ty);a.vertices[i+1]=q[0];a.vertices[i+2]=q[1];i+=4;}}
return a;
}
function renamed(a,name){a=clone(a);a.name='maoding/'+name;a.path=a.name;return a;}
const at=data.skins[0].attachments;
const params={headLift:12,bodyScaleY:.6,bodyOffsetY:22,pelvisScaleY:.605,pelvisOffsetY:5.6,handY:25.5};
at.body.body=renamed(transformMesh(knight.attachments.body.body,params.bodyScaleY,params.bodyOffsetY),'body');
at.body.body2=renamed(knight.attachments.body.body2,'body2');
at.body.body2.height*=params.bodyScaleY;at.body.body2.y=29;
at.pelvis.pelvis=renamed(transformMesh(knight.attachments.pelvis.pelvis,params.pelvisScaleY,params.pelvisOffsetY),'pelvis');
const oldHead=JSON.parse(fs.readFileSync(asset+'/MaoDingV2/jiemao.json','utf8')).skins[0].attachments.hood.hood;
at.hood.hood=renamed(transformMesh(oldHead,1,params.headLift),'hood');
for(const sn of ['eye','eye_']){
at[sn]=clone(human.attachments[sn]);
for(const [key,a]of Object.entries(at[sn])){
const name=key==='eye2'?'eye2':sn==='eye_'?'eye_':'eye',b=byName[src.slots.find(s=>s.name===sn).bone],wx=b.a*(a.x||0)+b.b*(a.y||0)+b.x,wy=b.c*(a.x||0)+b.d*(a.y||0)+b.y;
const q=inverse(b,wx,wy+params.headLift);a.x=q[0];a.y=q[1];a.width=key==='eye2'?15:14;a.height=key==='eye2'?13:17;a.name='maoding/'+name;a.path=a.name;
}
}
for(const [slot,key,x,width,height]of [['arm2','arm',-27,20,14],['arm_','arm_',28,16,15]]){
const a=renamed(human.attachments[slot][key],key),b=byName[src.slots.find(s=>s.name===slot).bone],q=inverse(b,x,params.handY);a.x=q[0];a.y=q[1];a.width=width;a.height=height;at[slot]={[key]:a};
}
function deadHand(part,cx,cy,w,h,sourceW,sourceH){
const xy=[cx-w/2,cy-h/2,cx-w/2,cy+h/2,cx+w/2,cy+h/2,cx+w/2,cy-h/2];
return {name:'maoding/'+part,path:'maoding/'+part,type:'mesh',uvs:[0,1,0,0,1,0,1,1],triangles:[0,1,2,2,3,0],vertices:[0,1,2,3].flatMap(i=>[1,1,xy[i*2],xy[i*2+1],1]),hull:4,edges:[0,2,2,4,4,6,6,0],width:sourceW,height:sourceH};
}
at.arm2.arm_dead=deadHand('arm',-37.5,19,20,14,32,21);
at.arm_.arm_dead=deadHand('arm_',21,19,16,15,24,22);
data.animations=clone(src.animations);
data.animations.die2.slots.arm2={attachment:[{name:'arm_dead'}]};
data.animations.die2.slots.arm_={attachment:[{name:'arm_dead'}]};
fs.writeFileSync(out+'/jiemao.json',JSON.stringify(data));
fs.writeFileSync(doc+'/attachment-adjustments.json',JSON.stringify({params,reason:'Expose independent trousers under the shortened jacket, overlap gloves with cuffs, preserve the approved head/body proportion.',originalBonesAndBoneAnimationTimelinesUnchanged:true,additionalDie2HandAttachmentSwitches:true,meshWeightsUnchanged:true,headMeshFromV2WithOneExtraCorner:true,changedAttachmentGeometry:['hood','body','body2','pelvis','arm2','arm_','eye','eye_']},null,2));
fs.writeFileSync(doc+'/build-request.txt','maoding-soldier-v3-fit-3');
console.log(JSON.stringify(params));
