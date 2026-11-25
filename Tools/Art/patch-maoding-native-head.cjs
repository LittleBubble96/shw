const fs=require('fs'),sharp=require('C:/Users/Administrator/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
module.exports=async function patch(){
const root='E:/xx/SHW',out=root+'/TEngine/UnityProject/Assets/AssetRaw/Actor/JieMao/MaoDingV2',doc=root+'/Doc/Art/JieMao/V2/MaoDing';
const input='C:/Users/Administrator/.codex/generated_images/01a1ca99-d6d7-7fa0-b9d4-698dcf294117/exec-a8f6b936-c9fd-4600-83cb-a567723e68af.png';
fs.copyFileSync(input,doc+'/Source/maoding-head-no-eyebrows.png');
await sharp(input).resize(312,280,{fit:'fill'}).png().toFile(out+'/Parts/hood.png');
const data=JSON.parse(fs.readFileSync(out+'/jiemao.json','utf8')),m=data.skins[0].attachments.hood.hood;
if(m.uvs.length===36){
 const groups=[];for(let i=0;i<m.vertices.length;){const n=m.vertices[i],len=1+n*4;groups.push(m.vertices.slice(i,i+len));i+=len;}
 const a=groups[10],b=groups[11],ratio=(1-m.uvs[20])/(m.uvs[22]-m.uvs[20]),ni=groups.length;
 if(a[0]!==1||b[0]!==1||a[1]!==4||b[1]!==4)throw new Error('Unexpected source head vertex registration');
 groups.push([1,4,a[2]+(b[2]-a[2])*ratio,a[3]+(b[3]-a[3])*ratio,1]);
 const uv=[...m.uvs,1,0],tri=[...m.triangles,11,ni,0,0,ni,1,1,ni,2],order=[2,3,4,5,6,7,8,9,10,11,ni,0,1,12,13,14,15,16,17],indices={};
 order.forEach((old,i)=>indices[old]=i);
 m.uvs=order.flatMap(i=>uv.slice(i*2,i*2+2));m.vertices=order.flatMap(i=>groups[i]);m.triangles=tri.map(i=>indices[i]);m.hull=11;
 m.edges=[];for(let i=0;i<11;i++)m.edges.push(i*2,((i+1)%11)*2);
}
data.skeleton.hash='maoding-native-cut-v2-final';fs.writeFileSync(out+'/jiemao.json',JSON.stringify(data));
let p=null;const layers=[];for(const line of fs.readFileSync(out+'/jiemao.atlas.txt','utf8').split(/\r?\n/)){
 if(line.startsWith('maoding/')||line==='shadow'){p={name:line};layers.push(p);}else if(p&&line.startsWith('  xy:'))[p.left,p.top]=line.split(':')[1].split(',').map(Number);
}
await sharp({create:{width:1024,height:1024,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite(layers.map(p=>({input:out+'/Parts/'+(p.name==='shadow'?'shadow':p.name.split('/')[1])+'.png',left:p.left,top:p.top}))).png().toFile(out+'/jiemao.png');
const audit=JSON.parse(fs.readFileSync(doc+'/native-registration.json','utf8'));
audit.meshesAndWeightsUnchanged=false;audit.bodyPelvisLegMeshesAndWeightsUnchanged=true;
audit.headMeshLocalExtension={addedVertices:1,bone:'hood_bone',existingVertexWeightsPreserved:true,reason:'Cover the new hair silhouette at the original top-right mesh boundary; no new bones or slots.'};
fs.writeFileSync(doc+'/native-registration.json',JSON.stringify(audit,null,2));
fs.writeFileSync(doc+'/build-request.txt','maoding-native-v2-final');
await require(root+'/Tools/Art/sync-maoding-native-parts.cjs')();
console.log('Updated only MaoDing head paint and added one local head-mesh corner.');};
if(require.main===module)module.exports().catch(e=>{console.error(e);process.exitCode=1;});