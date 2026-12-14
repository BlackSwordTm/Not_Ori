using UnityEngine;
namespace ForestSpiritFresh
{
    // The two approved head drawings use matching topology. Morph the surface, not two silhouettes.
    internal sealed class SpiritTurnHead
    {
        sealed class Part
        {
            public readonly SkinnedMeshRenderer profile,idle;
            public readonly MeshRenderer renderer;
            public readonly Mesh mesh;
            readonly Vector3[] p,i,posed;
            readonly BoneWeight[] w0,w1;
            readonly Matrix4x4[] b0,b1,m0,m1;
            readonly Transform[] bones;
            readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
            static readonly int Morph=Shader.PropertyToID("_MorphHead");
            static readonly int Mix=Shader.PropertyToID("_HeadMix");
            float old=-1;
            public Part(SpiritRig2D rig,string n){
                profile=rig.skins[0].transform.Find(n).GetComponent<SkinnedMeshRenderer>();
                idle=rig.skins[1].transform.Find(n).GetComponent<SkinnedMeshRenderer>();
                var a=profile.sharedMesh;var b=idle.sharedMesh;
                if(a.vertexCount!=b.vertexCount)throw new System.InvalidOperationException("Head topology mismatch: "+n);
                p=a.vertices;i=b.vertices;posed=new Vector3[p.Length];w0=a.boneWeights;w1=b.boneWeights;
                b0=a.bindposes;b1=b.bindposes;m0=new Matrix4x4[b0.Length];m1=new Matrix4x4[b1.Length];bones=rig.bones;
                var go=new GameObject(n+" (stance morph)");go.transform.SetParent(rig.space,false);
                mesh=Object.Instantiate(a);mesh.MarkDynamic();mesh.uv2=b.uv;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=profile.sharedMaterials;
                renderer.sortingLayerID=profile.sortingLayerID;renderer.sortingOrder=profile.sortingOrder;
                profile.enabled=idle.enabled=false;
            }
            static Vector3 Point(Vector3 p,BoneWeight w,Matrix4x4[] m){
                var q=w.weight0*m[w.boneIndex0].MultiplyPoint3x4(p);
                if(w.weight1>0)q+=w.weight1*m[w.boneIndex1].MultiplyPoint3x4(p);
                if(w.weight2>0)q+=w.weight2*m[w.boneIndex2].MultiplyPoint3x4(p);
                if(w.weight3>0)q+=w.weight3*m[w.boneIndex3].MultiplyPoint3x4(p);
                return q;
            }
            public void Draw(float t){
                var local=renderer.transform.worldToLocalMatrix;
                if(t>0)
                    for(int j=0;j<m0.Length;j++)m0[j]=local*bones[j].localToWorldMatrix*b0[j];
                if(t<1)
                    for(int j=0;j<m1.Length;j++)m1[j]=local*bones[j].localToWorldMatrix*b1[j];
                for(int j=0;j<posed.Length;j++)
                    posed[j]=t>=1?Point(p[j],w0[j],m0):t<=0?Point(i[j],w1[j],m1):Vector3.LerpUnclamped(Point(i[j],w1[j],m1),Point(p[j],w0[j],m0),t);
                mesh.vertices=posed;mesh.RecalculateBounds();
                if(Mathf.Approximately(t,old))return;
                old=t;renderer.GetPropertyBlock(block);block.SetFloat(Morph,1);
                block.SetFloat(Mix,t);renderer.SetPropertyBlock(block);
            }
            public void Dispose(){
                if(profile)profile.enabled=true;if(idle)idle.enabled=true;
                Free(mesh);if(renderer)Free(renderer.gameObject);
            }
        }
        readonly Part[] parts;
        readonly SpiritRig2D rig;
        readonly SpiritProfileShape.ProfileSurface[] stance;
        float amount;
        public SpiritTurnHead(SpiritRig2D rig){
            this.rig=rig;parts=new[]{new Part(rig,"Ear low"),new Part(rig,"Ear high"),new Part(rig,"Ivory mask")};
            var body=new System.Collections.Generic.List<SpiritProfileShape.ProfileSurface>();
            foreach(var renderer in rig.skins[1].GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                if(renderer.name=="Ivory mask"||renderer.name=="Ear low"||renderer.name=="Ear high")continue;
                body.Add(new SpiritProfileShape.ProfileSurface(renderer,renderer.sharedMesh));
            }
            stance=body.ToArray();
            rig.EarsPosed+=Update;
        }
        public bool Owns(Renderer r){foreach(var p in parts)if(r==p.renderer)return true;return false;}
        public void Set(float t){
            bool changed=!Mathf.Approximately(amount,t);amount=t;
            if(changed||!Application.isPlaying)Update();
        }
        void Update(){
            foreach(var p in parts)p.Draw(amount);
            bool blend=amount>0f&&amount<1f;
            foreach(var s in stance){
                s.original.enabled=!blend;s.draw.enabled=blend;
                if(blend)s.Update();
            }
        }
        public void Dispose(){if(rig)rig.EarsPosed-=Update;foreach(var p in parts)p.Dispose();
            foreach(var s in stance){if(s.original)s.original.enabled=true;Free(s.mesh);if(s.draw)Free(s.draw.gameObject);}
        }
        static void Free(Object o){if(o){if(Application.isPlaying)Object.Destroy(o);else Object.DestroyImmediate(o);}}
    }
}