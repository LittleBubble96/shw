using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using Spine;
class Loader:TextureLoader { public void Load(AtlasPage page,string path){page.rendererObject=path;} public void Unload(object obj){} }
class Program {
static void Main(string[] args) {
try {
string root=args[0];
var atlas=new Atlas(new StringReader(File.ReadAllText(Path.Combine(root,"jiemao.atlas.txt"))),root,new Loader());
var parser=new SkeletonJson(new AtlasAttachmentLoader(atlas));
var data=parser.ReadSkeletonData(new StringReader(File.ReadAllText(Path.Combine(root,"jiemao.json"))));
Console.WriteLine("Loaded bones="+data.Bones.Count+" skins="+data.Skins.Count);
var frames=new List<object>();
foreach(string skin in (args.Length>2?args[2].Split(','):new[]{"maoding","yuyan","bailu","yehang"}))
foreach(string clip in new[]{"idle","run","die","die2"}) {
var animation=data.FindAnimation(clip)??throw new Exception("Missing animation "+clip);
for(int frame=0;frame<8;frame++) {
var skeleton=new Skeleton(data);
skeleton.SetSkin(skin); skeleton.SetupPose();
var state=new AnimationState(new AnimationStateData(data));
state.SetAnimation(0,clip,clip=="idle"||clip=="run");
float t=animation.Duration*frame/7f;
state.Update(t); state.Apply(skeleton);
skeleton.Time=t; skeleton.UpdateWorldTransform(Physics.Reset);
var polygons=new List<object>();
foreach(var slot in skeleton.DrawOrder.AppliedPose) {
var pose=slot.AppliedPose; var attachment=pose.Attachment;
float[] vertices,uvs;int[] triangles;string name;
if(attachment is RegionAttachment ra) {
int si=ra.Sequence.ResolveIndex(pose);vertices=new float[8];
ra.ComputeWorldVertices(slot,ra.Sequence.GetOffsets(si),vertices,0);
uvs=ra.Sequence.GetUVs(si); triangles=new[]{0,1,2,2,3,0};name=ra.Path;
} else if(attachment is MeshAttachment ma) {
int si=ma.Sequence.ResolveIndex(pose);vertices=new float[ma.WorldVerticesLength];
ma.ComputeWorldVertices(skeleton,slot,vertices);
uvs=ma.Sequence.GetUVs(si);triangles=ma.Triangles;name=ma.Path;
} else continue;
foreach(float value in vertices) if(float.IsNaN(value)||float.IsInfinity(value))throw new Exception("Nonfinite vertices");
polygons.Add(new {slot=slot.Data.Name,name,vertices,uvs,triangles});
}
if(polygons.Count<6)throw new Exception("Incomplete skin "+skin+" "+clip);
frames.Add(new{skin,clip,index=frame,time=t,polygons});
}
Console.WriteLine(skin+" "+clip+" "+animation.Duration+"s OK");
}
File.WriteAllText(args[1],JsonSerializer.Serialize(frames));
} catch(Exception e) {Console.Error.WriteLine(e.ToString());Environment.ExitCode=1;}
}
}
