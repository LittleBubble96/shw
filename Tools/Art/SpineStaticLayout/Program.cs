using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using Spine;
sealed class StaticTextureLoader:TextureLoader {public void Load(AtlasPage p,string path){p.rendererObject=path;}public void Unload(object obj){}}
static class Program{
static void Main(string[] args){
string source=args[0],target=args[1];
var atlas=new Atlas(new StringReader(File.ReadAllText(Path.Combine(source,"Export/redhood.atlas.txt"))),source,new StaticTextureLoader());
var data=new SkeletonJson(new AtlasAttachmentLoader(atlas)).ReadSkeletonData(new StringReader(File.ReadAllText(Path.Combine(source,"Export/redhood.json"))));
var result=new Dictionary<string,object>();
foreach(var mode in new[]{"standing","down-reference"}){
var skeleton=new Skeleton(data);skeleton.SetSkin("skin_3");skeleton.SetupPose();
var state=new AnimationState(new AnimationStateData(data));
string clip=mode=="standing"?"idle":"down";state.SetAnimation(0,clip,false);state.Update(mode=="standing"?0:.1f);state.Apply(skeleton);
skeleton.UpdateWorldTransform(Physics.Reset);
var polygons=new List<object>();
foreach(var slot in skeleton.DrawOrder.AppliedPose){
var pose=slot.AppliedPose;var attachment=pose.Attachment;float[] vertices,uvs;int[] triangles;string name;
if(attachment is RegionAttachment ra){int si=ra.Sequence.ResolveIndex(pose);vertices=new float[8];ra.ComputeWorldVertices(slot,ra.Sequence.GetOffsets(si),vertices,0);uvs=ra.Sequence.GetUVs(si);triangles=new[]{0,1,2,2,3,0};name=ra.Path;}
else if(attachment is MeshAttachment ma){int si=ma.Sequence.ResolveIndex(pose);vertices=new float[ma.WorldVerticesLength];ma.ComputeWorldVertices(skeleton,slot,vertices);uvs=ma.Sequence.GetUVs(si);triangles=ma.Triangles;name=ma.Path;}
else continue;
polygons.Add(new{slot=slot.Data.Name,name,vertices,uvs,triangles});
}result[mode]=polygons;
}
Directory.CreateDirectory(Path.GetDirectoryName(target)!);File.WriteAllText(target,JsonSerializer.Serialize(result));Console.WriteLine("Exported original standing layout and one down reference. No source assets or animation data changed.");
}
}
