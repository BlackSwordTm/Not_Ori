using System.Collections.Generic;
using UnityEngine;

namespace ForestSpiritFresh
{
    // Repose the drawn profile contours, not a generic tube. In bind, the transform
    // is an identity: every point on the fingers, calf and ankle stays on the drawing.
    public sealed class SpiritProfileShape
    {
        sealed class Limb
        {
            public int bone;
            public bool arm,far,fist;
            public SkinnedMeshRenderer original;
            public MeshRenderer draw;
            public Mesh mesh;
            public Vector3[] posed;
            public Vector3[] rest;
            public Color32[] color;
            public Cut[] cuts;
        }
        struct Cut
        {
            public float f,side,along;
        }
        struct Segment
        {
            public Vector2 a,b,c,u,v,pre,post;
            public float ll,lr,f0,f1,cross,flex;
            public Segment(Vector2 a,Vector2 b,Vector2 c,bool arm){
                this.a=a;this.b=b;this.c=c;
                ll=Vector2.Distance(a,b);lr=Vector2.Distance(b,c);
                u=(b-a)/Mathf.Max(.001f,ll);v=(c-b)/Mathf.Max(.001f,lr);
                float bend=Mathf.Acos(Mathf.Clamp(Vector2.Dot(u,v),-1f,1f));
                flex=Sm((bend-.20f)/1.38f);cross=u.x*v.y-u.y*v.x;
                float trim=Mathf.Lerp(arm?.042f:.053f,arm?.082f:.107f,flex);
                f0=1f-trim/ll;f1=1f+trim/lr;
                pre=b-u*trim;post=b+v*trim;
            }
            public void At(float f,out Vector2 center,out Vector2 tangent,out float safeInner){
                safeInner=5;
                if(f<f0){center=a+u*(ll*f);tangent=u;return;}
                if(f>f1){center=b+v*(lr*(f-1));tangent=v;return;}
                float t=(f-f0)/(f1-f0),s=1-t;
                center=s*s*pre+2*s*t*b+t*t*post;
                var d=2*(s*(b-pre)+t*(post-b));
                var dd=2*(post-2*b+pre);
                tangent=d.sqrMagnitude>.000001f?d.normalized:Normal(u)*Mathf.Sign(cross);
                float k=Mathf.Abs(d.x*dd.y-d.y*dd.x)/Mathf.Max(.000001f,d.sqrMagnitude*d.magnitude);
                safeInner=Mathf.Max(.026f,.89f/Mathf.Max(.04f,k));
            }
        }
        readonly Limb[] limbs=new Limb[4];
        readonly SkinnedMeshRenderer[] footSource=new SkinnedMeshRenderer[2];
        readonly MeshRenderer[] footDraw=new MeshRenderer[2];
        readonly Mesh[] feet=new Mesh[2];
        readonly SkinnedMeshRenderer torso;
        readonly Mesh torsoOriginal,torsoProfile;
        internal sealed class ProfileSurface
        {
            public readonly SkinnedMeshRenderer original;
            public readonly MeshRenderer draw;
            public readonly Mesh mesh;
            readonly Vector3[] source,posed;
            readonly Transform[] bones;
            readonly Matrix4x4[] bind,skin;
            readonly BoneWeight[] weights;
            public ProfileSurface(SkinnedMeshRenderer src,Mesh template){
                original=src;
                var go=new GameObject(src.name+" (profile skin)");
                go.transform.SetParent(src.transform,false);
                mesh=Object.Instantiate(template);mesh.MarkDynamic();
                source=template.vertices;posed=new Vector3[source.Length];
                bind=template.bindposes;weights=template.boneWeights;bones=src.bones;skin=new Matrix4x4[bind.Length];
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                draw=go.AddComponent<MeshRenderer>();draw.sharedMaterials=src.sharedMaterials;
                draw.sortingLayerID=src.sortingLayerID;draw.sortingOrder=src.sortingOrder;draw.enabled=false;
            }
            public void Update(){
                // Keep the skin in renderer-local units and let one shared transform mirror the whole profile.
                var local=draw.transform.worldToLocalMatrix;
                for(int i=0;i<bind.Length;i++)skin[i]=local*bones[i].localToWorldMatrix*bind[i];
                for(int i=0;i<posed.Length;i++){
                    var w=weights[i];var p=source[i];
                    var q=w.weight0*skin[w.boneIndex0].MultiplyPoint3x4(p);
                    if(w.weight1>0)q+=w.weight1*skin[w.boneIndex1].MultiplyPoint3x4(p);
                    if(w.weight2>0)q+=w.weight2*skin[w.boneIndex2].MultiplyPoint3x4(p);
                    if(w.weight3>0)q+=w.weight3*skin[w.boneIndex3].MultiplyPoint3x4(p);
                    posed[i]=q;
                }
                mesh.vertices=posed;mesh.RecalculateBounds();
            }
        }
        readonly ProfileSurface[] surfaces=new ProfileSurface[4];
        readonly SpiritRig2D rig;
        bool active;
        static readonly string[] Names={"Near leg","Far leg","Near arm","Far arm"};
        static readonly int[] Bones={9,12,15,18};

        public SpiritProfileShape(SpiritRig2D rig,bool drawHead=true,bool fists=false)
        {
            this.rig=rig;
            for(int i=0;i<4;i++){
                var src=rig.skins[0].transform.Find(Names[i]).GetComponent<SkinnedMeshRenderer>();
                var o=new GameObject(Names[i]+" (drawn contour)");
                o.transform.SetParent(rig.skins[0].transform,false);
                var mesh=DenseMesh(src.sharedMesh);
                mesh.name=Names[i]+" / drawn flexible profile";mesh.MarkDynamic();
                o.AddComponent<MeshFilter>().sharedMesh=mesh;
                var draw=o.AddComponent<MeshRenderer>();draw.sharedMaterial=src.sharedMaterial;draw.enabled=false;
                var l=new Limb{bone=Bones[i],arm=i>=2,fist=fists&&i>=2,far=(i&1)!=0,original=src,draw=draw,mesh=mesh};
                l.rest=mesh.vertices;l.posed=new Vector3[l.rest.Length];l.cuts=new Cut[l.rest.Length];l.color=new Color32[l.rest.Length];
                var bind=new Segment(rig.ProfileRest(l.bone),rig.ProfileRest(l.bone+1),rig.ProfileRest(l.bone+2),l.arm);
                for(int j=0;j<l.rest.Length;j++){
                    Vector2 q=l.rest[j];
                    // Vertical cuts in the illustration preserve their asymmetry around the bone.
                    float f=q.y>=bind.b.y?(bind.a.y-q.y)/(bind.a.y-bind.b.y):1+(bind.b.y-q.y)/(bind.b.y-bind.c.y);
                    bind.At(f,out var center,out var tangent,out _);
                    l.cuts[j]=new Cut{f=f,side=Vector2.Dot(q-center,Normal(tangent)),along=Vector2.Dot(q-center,tangent)};
                    l.color[j]=Ink(l.arm,l.far,f,l.cuts[j].side);
                }
                mesh.colors32=l.color;limbs[i]=l;
            }
            for(int i=0;i<2;i++){
                string name=i==0?"Near foot":"Far foot";
                var src=rig.skins[0].transform.Find(name).GetComponent<SkinnedMeshRenderer>();
                int ankle=Bones[i]+2;
                var go=new GameObject(name+" (rigid volume)");
                go.transform.SetParent(rig.bones[ankle],false);
                var mesh=Object.Instantiate(src.sharedMesh);mesh.name=name+" / profile";
                var center=rig.ProfileRest(ankle);var vertices=mesh.vertices;var colors=mesh.colors32;
                for(int v=0;v<vertices.Length;v++){
                    vertices[v]-=center;
                    float t=Sm((vertices[v].y+.16f)/.22f);
                    colors[v]=Brown(Mathf.Lerp(.96f,1.025f,t)*(i==0?1f:.79f));
                }
                mesh.vertices=vertices;mesh.colors32=colors;mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var draw=go.AddComponent<MeshRenderer>();draw.sharedMaterial=src.sharedMaterial;draw.enabled=false;
                footSource[i]=src;footDraw[i]=draw;feet[i]=mesh;
            }
            torso=rig.skins[0].transform.Find("Torso and neck").GetComponent<SkinnedMeshRenderer>();
            torsoOriginal=torso.sharedMesh;torsoProfile=Object.Instantiate(torsoOriginal);
            torsoProfile.name="Drawn profile / torso";
            var body=torsoProfile.vertices;var bodyColor=torsoProfile.colors32;
            for(int i=0;i<body.Length;i++){
                var q=body[i];
                float hip=Sm((q.y-1.24f)/.10f)*Sm((1.71f-q.y)/.24f);
                float ribs=Sm((q.y-1.58f)/.19f)*Sm((2.16f-q.y)/.13f);
                // Keep the readable reference contour: full rib cage, a soft waist and a shallow rear hip.
                q.x-=.023f*hip*Sm((q.x+.022f)/.17f);
                q.x-=.024f*ribs*Sm((-q.x-.06f)/.19f);
                float light=1f+.115f*Mathf.Exp(-Mathf.Pow((q.x+.115f)/.145f,2)-Mathf.Pow((q.y-1.76f)/.46f,2));
                bodyColor[i]=Brown(light);
                body[i]=q;
            }
            torsoProfile.vertices=body;torsoProfile.colors32=bodyColor;torsoProfile.RecalculateBounds();
            surfaces[0]=new ProfileSurface(torso,torsoProfile);
            int k=1;
            if(drawHead)foreach(string name in new[]{"Ivory mask","Ear high","Ear low"}){
                var src=rig.skins[0].transform.Find(name).GetComponent<SkinnedMeshRenderer>();
                surfaces[k++]=new ProfileSurface(src,src.sharedMesh);
            }
            rig.EarsPosed+=UpdateSurfaces;
        }
        public void Set(SpiritRig2D rig,bool enable)
        {
            if(enable!=active){
                active=enable;
                foreach(var l in limbs){l.original.enabled=!enable;l.draw.enabled=enable;}
                for(int i=0;i<2;i++){footSource[i].enabled=!enable;footDraw[i].enabled=enable;}
                foreach(var surface in surfaces)if(surface!=null){surface.original.enabled=!enable;surface.draw.enabled=enable;}
            }
            if(enable){foreach(var l in limbs)Reshape(rig,l);UpdateSurfaces();}
        }
        void UpdateSurfaces(){
            if(active)foreach(var surface in surfaces)surface?.Update();
        }
        public void Dispose()
        {
            if(rig)rig.EarsPosed-=UpdateSurfaces;
            foreach(var surface in surfaces)if(surface!=null){
                if(surface.original)surface.original.enabled=true;
                Free(surface.mesh);if(surface.draw)Free(surface.draw.gameObject);
            }
            Free(torsoProfile);
            for(int i=0;i<2;i++){
                if(footSource[i])footSource[i].enabled=true;
                Free(feet[i]);if(footDraw[i])Free(footDraw[i].gameObject);
            }
            foreach(var l in limbs)if(l!=null){
                if(l.original)l.original.enabled=true;
                Free(l.mesh);if(l.draw)Free(l.draw.gameObject);
            }
        }
        static void Free(Object o){if(o){if(Application.isPlaying)Object.Destroy(o);else Object.DestroyImmediate(o);}}
        static Vector2 Pos(SpiritRig2D r,Transform b)=>r.space.InverseTransformPoint(b.position);
        static Vector2 Normal(Vector2 d)=>new Vector2(-d.y,d.x);
        static float Sm(float x){x=Mathf.Clamp01(x);return x*x*(3-2*x);}
        static Color32 Brown(float t)=>new Color32((byte)(57*t),(byte)(48*t),(byte)(42*t),255);
        static Color32 Ink(bool arm,bool far,float f,float side){
            float tone=(far?.79f:1f)*(.93f+.10f*Mathf.Exp(-Mathf.Pow((side+.018f)/.19f,2)));
            float band=(arm?.74f:.69f)*Mathf.Exp(-Mathf.Pow((f-(arm?2.16f:1.04f))/(arm?.49f:.55f),2));
            return new Color32((byte)(Mathf.Lerp(57,100,band)*tone),(byte)(Mathf.Lerp(48,87,band)*tone),(byte)(Mathf.Lerp(42,78,band)*tone),255);
        }
        static Mesh DenseMesh(Mesh original)
        {
            var v=new List<Vector3>(original.vertices);
            var triangles=original.triangles;
            var cuts=new Dictionary<ulong,int>(triangles.Length);
            var result=new List<int>(triangles.Length*4);
            int Mid(int a,int b){
                if(a>b){int c=a;a=b;b=c;}
                ulong hash=((ulong)(uint)a<<32)|(uint)b;
                if(cuts.TryGetValue(hash,out int i))return i;
                i=v.Count;cuts.Add(hash,i);v.Add((v[a]+v[b])*.5f);return i;
            }
            for(int i=0;i<triangles.Length;i+=3){
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                int x=Mid(a,b),y=Mid(b,c),z=Mid(c,a);
                result.Add(a);result.Add(x);result.Add(z);
                result.Add(x);result.Add(b);result.Add(y);
                result.Add(z);result.Add(y);result.Add(c);
                result.Add(x);result.Add(y);result.Add(z);
            }
            var m=new Mesh();m.SetVertices(v);m.SetTriangles(result,0);return m;
        }
        static float Bell(float t,float center,float width){
            float d=(t-center)/width;return Mathf.Exp(-d*d);
        }
        // Keep the drawn width along the bones: only the short hinge region changes.
        static Color32 FlexInk(bool arm,bool far,float f,float side,bool inner,float bend)
        {
            var baseColor=Ink(arm,far,f,side);
            float edge=Sm(Mathf.Abs(side)/(arm?.053f:.072f));
            float cap=inner?0:Bell(f,1.005f,arm?.085f:.098f)*(.34f+.66f*edge);
            float fold=inner?Bell(f,1.02f,.064f)*(.52f+.48f*edge):0;
            float d=bend*(cap*10f-fold*13f);
            if(far)d*=.78f;
            return new Color32((byte)Mathf.Clamp(baseColor.r+d,0,255),
                (byte)Mathf.Clamp(baseColor.g+d*.87f,0,255),(byte)Mathf.Clamp(baseColor.b+d*.75f,0,255),255);
        }
        public float OpenHands { get; set; }
        void Reshape(SpiritRig2D r,Limb l)
        {
            var wrist=r.bones[l.bone+2];
            var restWrist=r.ProfileRest(l.bone+2);
            var seg=new Segment(Pos(r,r.bones[l.bone]),Pos(r,r.bones[l.bone+1]),Pos(r,wrist),l.arm);
            for(int i=0;i<l.cuts.Length;i++){
                var q=l.cuts[i];float f=q.f;
                seg.At(f,out var center,out var tangent,out var limit);
                bool inner=seg.cross*q.side>0;
                float d=q.side;
                float hinge=Bell(f,1.008f,l.arm?.106f:.113f);
                if(inner){
                    if(Mathf.Abs(d)>limit)d=Mathf.Lerp(d,Mathf.Sign(d)*limit,.80f*seg.flex);
                    d*=1f-.16f*seg.flex*hinge;
                }else{
                    // A small angular cap on the joint itself, never a muscle bulge.
                    float edge=Sm(Mathf.Abs(q.side)/(l.arm?.048f:.066f));
                    float cap=Mathf.Max(0,1-Mathf.Abs(f-1.012f)/(l.arm?.109f:.117f));
                    d+=Mathf.Sign(d)*(l.arm?.014f:.018f)*seg.flex*edge*cap;
                }
                l.color[i]=FlexInk(l.arm,l.far,f,q.side,inner,seg.flex);
                Vector2 pos=center+Normal(tangent)*d+tangent*q.along;
                if(l.arm&&f>1.83f){
                    // The hand is the original drawn silhouette, with its own thumb and tapered fingertips.
                    var offset=l.rest[i]-restWrist;
                    if(l.fist){
                        // Fold the thumb into the palm and shorten the fingers without changing the wrist.
                        Vector2 open=offset;
                        float curl=Sm((.036f-offset.y)/.108f);
                        float thumb=Mathf.Max(0f,(l.far?offset.x:-offset.x)-.040f);
                        offset.x+=(l.far?-1f:1f)*thumb*.78f*curl;
                        offset.x=offset.x*(1f+.12f*curl)+(l.far?1f:-1f)*.012f*curl;
                        offset.y+=.50f*Mathf.Max(0f,-offset.y-.014f)+thumb*.40f*curl;
                        float ridge=Bell(offset.y,-.087f,.023f)*Bell(offset.x,l.far?.015f:-.023f,.047f);
                        var ink=l.color[i];
                        offset=Vector2.Lerp(offset,open,OpenHands);
                        float light=ridge*(l.far?9f:13f)*(1f-OpenHands);
                        l.color[i]=new Color32((byte)(ink.r+light),(byte)(ink.g+light*.83f),(byte)(ink.b+light*.68f),255);
                    }
                    var rigid=(Vector2)r.space.InverseTransformPoint(wrist.TransformPoint(offset));
                    pos=Vector2.Lerp(pos,rigid,Sm((f-1.83f)/.30f));
                }
                l.posed[i]=new Vector3(pos.x,pos.y,l.rest[i].z);
            }
            l.mesh.vertices=l.posed;l.mesh.colors32=l.color;l.mesh.RecalculateBounds();
        }
    }
}
