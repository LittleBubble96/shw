const fs=require('fs'),sharp=require('C:/Users/Administrator/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
module.exports=async function sync(){
const root='E:/xx/SHW',out=root+'/TEngine/UnityProject/Assets/AssetRaw/Actor/JieMao/MaoDingV2',doc=root+'/Doc/Art/JieMao/V2/MaoDing',src=root+'/TEngine/UnityProject/Assets/AssetOther/Layer Lab/2D Characters-Cute Adventurers/Spine/redhood';
fs.mkdirSync(out+'/PartsNative/maoding',{recursive:true});
for(const name of fs.readdirSync(out+'/Parts').filter(n=>n.endsWith('.png'))){
 const shadow=name==='shadow.png',m=await sharp(src+'/'+(shadow?'':'skin_6/')+name).metadata();
 await sharp(out+'/Parts/'+name).resize(m.width,m.height,{fit:'fill'}).png().toFile(out+'/PartsNative/'+(shadow?'':'maoding/')+name);
}
const p=out+'/jiemao.json',d=JSON.parse(fs.readFileSync(p,'utf8'));d.skeleton.images='./PartsNative/';fs.writeFileSync(p,JSON.stringify(d));
fs.writeFileSync(doc+'/build-request.txt','maoding-native-v2-delivery');
}; if(require.main===module)module.exports().catch(e=>{console.error(e);process.exitCode=1;});