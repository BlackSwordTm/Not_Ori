using System.Collections.Generic;
using UnityEngine;

namespace ForestSpiritFresh
{
    // Visual-only cloth. No forces are applied to the player or to the animation rig.
    [DefaultExecutionOrder(180)]
    public sealed class SpiritFlowCloth : MonoBehaviour
    {
        public SpiritFlowVisual flow;
        public Material clothInk;
        public bool manual;
        public bool visible = true;
        [Range(0f,1f), Tooltip("How readily the cape unfolds. Changes bend recovery, not fabric length.")]
        public float capeSpring = .56f;
        public float MaxStretch { get; private set; }
        public float HemTrail { get; private set; }
        public float ScarfTrail { get; private set; }
        public float ScarfLift { get; private set; }
        public Vector2 ScarfTip { get; private set; }
        public Vector2 SecondScarfTip { get; private set; }
        public float SecondScarfTrail { get; private set; }
        public float ScarfFacing { get; private set; }
        public float ScarfFold { get; private set; }
        public float CurtainGap { get; private set; }
        public float CapeSeamError { get; private set; }
        public float NearHandReveal { get; private set; }
        public float FarHandReveal { get; private set; }
        public float RestAmount => restAge / 7f;
        public int PanelCount => cloth.Count;

        const float SimDt = 1f / 120f;
        const int Across = 5;
        readonly List<Panel> cloth = new List<Panel>(5);
        readonly Renderer[,] armArt=new Renderer[2,3];
        readonly float[,] armDepth=new float[2,3];
        public bool ArmCovered(int side)
        {
            return armArt[side,0]&&armArt[side,0].forceRenderingOff
                &&armArt[side,1]&&armArt[side,1].forceRenderingOff
                &&(!armArt[side,2]||armArt[side,2].forceRenderingOff);
        }
        public float CapeProfile { get; private set; }
        public float RearLiningOverhang { get; private set; }
        float capeViewVelocity;
        public float TorsoCoverage()
        {
            int hits=0;
            Vector2 chest=rig.space.InverseTransformPoint(rig.bones[1].position);
            Vector2 hip=rig.space.InverseTransformPoint(rig.bones[0].position);
            for(int r=1;r<=4;r++)for(int x=-1;x<=1;x++){
                var p=Vector2.Lerp(chest,hip,r*.183f)+new Vector2(x*.082f,0f);
                if(CapeOver(p,-.04f))hits++;
            }
            return hits/12f;
        }
        bool CapeOver(Vector2 local,float beforeZ)
        {
            for(int i=0;i<3;i++)if(cloth[i].Covers(local,beforeZ))return true;
            return false;
        }
        public bool ArmExtremityVisible(int side,bool hand)
        {
            int k=side==0?15:18;
            Vector2 a=rig.space.InverseTransformPoint(rig.bones[k].position);
            Vector2 b=rig.space.InverseTransformPoint(rig.bones[k+1].position);
            Vector2 c=rig.space.InverseTransformPoint(rig.bones[k+2].position);
            Vector2 p=hand?c+(c-b).normalized*.054f:Vector2.Lerp(a,b,.30f);
            return !ArmCovered(side)&&!CapeOver(p,side==0?-.11f:.04f);
        }
        MeshRenderer collar;
        Mesh collarMesh;
        Material ink;
        SpiritRig2D rig;
        float acc, elapsed, restAge = 7f, priorFace;
        Vector2 priorAnchor, smoothAir;
        int resetAt = -1;
        float bestFloor;
        bool floorPresent, ready, shown;
        static readonly string[] ArmNames = {"Near arm","Far arm"};

        struct Link
        {
            public int a,b;
            public float distance, strength;
            public Link(int a,int b,float d,float s){this.a=a;this.b=b;distance=d;strength=s;}
        }

        sealed class Panel
        {
            public readonly int rows;
            public readonly bool ribbon, secondary;
            public readonly Vector2[] cut,position,previous,goal,oldGoal;
            public readonly Vector3[] posed, smoothed;
            readonly float[] roll, rollSpeed;


            readonly Color32[] capeBase, capeTint, smoothCapeTint;
            const int RenderSubdiv = 4;
            public float MidFold {get;private set;}

            public int SewnEdge=-1;
            public float SewnDepth;

            public readonly Link[] links;
            public readonly Mesh mesh;
            public readonly MeshRenderer renderer;
            public readonly float z,drag,gravity;

            public Panel(Transform parent,Material mat,string title,Vector2[] seamA,Vector2[] seamB,
                         Color32 edge,Color32 light,float z,float drag,float gravity,bool ribbon,bool secondary)
            {
                rows=seamA.Length;this.z=z;this.drag=drag;this.gravity=gravity;this.ribbon=ribbon;this.secondary=secondary;
                int n=rows*Across;
                cut=new Vector2[n];position=new Vector2[n];previous=new Vector2[n];
                goal=new Vector2[n];oldGoal=new Vector2[n];posed=new Vector3[n];
                var vertices=new Color32[n];var tris=new List<int>();var constraints=new List<Link>();
                for(int r=0;r<rows;r++){
                    float t=(float)r/(rows-1);
                    for(int i=0;i<Across;i++){
                        float w=(float)i/(Across-1);int k=r*Across+i;
                        var p=Vector2.Lerp(seamA[r],seamB[r],w);
                        // Extend only from the knot outward, preserving the width and collar seam.
                        if(ribbon) p.x=seamA[0].x+(p.x-seamA[0].x)*1.34f;
                        if(!ribbon&&r==rows-1) p.y+= (i==1?.065f:i==2?-.037f:i==3?.058f:0f);
                        cut[k]=p;
                        // Subtle stripes represent folds in the weave, not painted outlines.
                        float fold=(i==1?.68f:i==3?.52f:i==2?.29f:.13f);
                        vertices[k]=(Color32)Color.Lerp(edge,light,Mathf.Clamp01(fold*(1-.38f*t)+(r==0?.08f:0f)));
                        if(r<rows-1&&i<Across-1){
                            tris.Add(k);tris.Add(k+Across);tris.Add(k+1);
                            tris.Add(k+1);tris.Add(k+Across);tris.Add(k+Across+1);
                        }
                    }
                }
                void L(int a,int b,float s){constraints.Add(new Link(a,b,Vector2.Distance(cut[a],cut[b]),s));}
                for(int r=0;r<rows;r++)for(int i=0;i<Across;i++){
                    int k=r*Across+i;
                    if(i+1<Across)L(k,k+1,ribbon?.94f:.87f);
                    if(r+1<rows){
                        L(k,k+Across,.96f);
                        if(i+1<Across){L(k,k+Across+1,ribbon?.53f:.32f);L(k+1,k+Across,ribbon?.53f:.32f);}
                    }
                    if(r+2<rows)L(k,k+2*Across,ribbon?.045f:Mathf.Lerp(.11f,.028f,r/(rows-1f)));
                }
                links=constraints.ToArray();
                var obj=new GameObject(title);obj.transform.SetParent(parent,false);
                mesh=new Mesh{name=title};mesh.MarkDynamic();mesh.vertices=posed;mesh.colors32=vertices;mesh.SetTriangles(tris,0);
                {
                    const int sub=RenderSubdiv;int samples=(rows-1)*sub+1;
                    smoothed=new Vector3[samples*Across];
                    if(ribbon){roll=new float[rows];rollSpeed=new float[rows];}
                    var tint=new Color32[smoothed.Length];var smoothTris=new List<int>();
                    for(int r=0;r<samples;r++)for(int col=0;col<Across;col++){
                        int k=r*Across+col,a=(r/sub)*Across+col,b=Mathf.Min(a+Across,n-1);
                        tint[k]=(Color32)Color.Lerp(vertices[a],vertices[b],(r%sub)/(float)sub);
                        if(r<samples-1&&col<Across-1){
                            smoothTris.Add(k);smoothTris.Add(k+Across);smoothTris.Add(k+1);
                            smoothTris.Add(k+1);smoothTris.Add(k+Across);smoothTris.Add(k+Across+1);
                        }
                    }
                    mesh.vertices=smoothed;mesh.colors32=tint;mesh.SetTriangles(smoothTris,0);
                    if(!ribbon){capeBase=vertices;capeTint=new Color32[n];smoothCapeTint=tint;}
                }
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
            }

            public void Seed()
            {
                for(int i=0;i<cut.Length;i++)previous[i]=position[i]=oldGoal[i]=goal[i];
                if(ribbon)for(int r=0;r<rows;r++){roll[r]=.38f;rollSpeed[r]=0f;}
            }

            public void Solve(float widthScale,float calm,Vector2 airflow,float ground,bool grounded,Vector2 pin,float face,float substep,float clock,float spring)
            {
                if(ribbon){SolveRibbon(widthScale,calm,airflow,ground,grounded,substep,clock);return;}
                SolveCape(widthScale,airflow,ground,grounded,pin,substep,spring);
            }

            void SolveRibbon(float scale,float calm,Vector2 airflow,float ground,bool grounded,float substep,float clock)
            {
                const int center=2;
                float damp=Mathf.Exp(-(secondary?3.25f:2.9f)*SimDt);
                Vector2 knot=Vector2.Lerp(oldGoal[center],goal[center],substep);
                position[center]=previous[center]=knot;
                for(int r=1;r<rows;r++){
                    int k=r*Across+center;
                    float u=r/(rows-1f),wave=clock*2.9f-u*6.4f+(secondary?1.18f:0f);
                    Vector2 p=position[k],d=p-previous[k];
                    // No gravity, no facing-relative target. Weak wind, mass and inextensible seams.
                    Vector2 force=airflow*(.46f+.70f*u)
                        +Vector2.up*(calm*(.20f+3.1f*Ease01(u)*Mathf.Sin(wave)));
                    // The rear ribbon catches a slightly lower stream of air, not gravity.
                    if(secondary) force.y-=Mathf.Abs(airflow.x)*.24f*u;
                    position[k]=p+d*damp+force*(SimDt*SimDt);
                    previous[k]=p;
                }
                for(int it=0;it<14;it++){
                    for(int r=1;r<rows;r++){
                        int b=r*Across+center,a=b-Across;
                        Vector2 d=position[b]-position[a];float len=d.magnitude;
                        float length=(cut[b]-cut[a]).magnitude*scale;
                        if(len<.00001f)continue;
                        Vector2 change=d*((len-length)/len);
                        if(r==1)position[b]-=change;
                        else{position[a]+=.5f*change;position[b]-=.5f*change;}
                    }
                    if(grounded)for(int r=2;r<rows;r++){
                        int k=r*Across+center;position[k].y=Mathf.Max(ground,position[k].y);
                    }
                }
                for(int r=1;r<rows;r++){
                    int k=r*Across+center;
                    Vector2 a=(position[k]-position[k-Across]).normalized;
                    Vector2 b=r+1<rows?(position[k+Across]-position[k]).normalized:a;
                    float u=r/(rows-1f),bend=Mathf.Atan2(a.x*b.y-a.y*b.x,Vector2.Dot(a,b));
                    float slip=Vector2.Dot((position[k]-previous[k])/SimDt-airflow*.35f,new Vector2(-a.y,a.x));
                    float torque=(roll[r-1]-roll[r])*17f-roll[r]*2.1f
                               +9.2f*Mathf.Clamp(bend,-.85f,.85f)
                               +Mathf.Clamp(slip*.6f,-2.4f,2.4f)
                               +calm*10.0f*Ease01(u/.90f)*Mathf.Sin(clock*2.9f-u*5.2f+.85f+(secondary?1.25f:0f));
                    rollSpeed[r]=(rollSpeed[r]+torque*SimDt)*Mathf.Exp(-3.15f*SimDt);
                    roll[r]=Mathf.Clamp(roll[r]+rollSpeed[r]*SimDt,-1.47f,1.47f);
                }
                MidFold=Mathf.Cos(roll[rows*2/3]);
            }

            void SolveCape(float widthScale,Vector2 airflow,float ground,bool grounded,Vector2 pin,float substep,float spring)
            {
                float damp=Mathf.Exp(-drag*SimDt);
                for(int k=0;k<cut.Length;k++){
                    int row=k/Across;
                    if(row==0){position[k]=previous[k]=Vector2.Lerp(oldGoal[k],goal[k],substep);continue;}
                    var p=position[k];
                    float s=(float)row/(rows-1);
                    // The shoulders hold the cut. Down at the hem, fabric hangs rather than
                    // being pulled towards an authored pose whenever the torso bobs.
                    float waist=1f-Ease01((s-.14f)/.77f);
                    float restoring=Mathf.Lerp(1.6f,3.8f,spring)+24f*waist*waist;
                                        float bias=z<-.20f?1.08f:z<0f?.90f:.97f;
                    Vector2 force=(goal[k]-p)*restoring+new Vector2(0f,-gravity)
                        +airflow*(.22f+.93f*s)*bias;
                    position[k]=p+(p-previous[k])*Mathf.Lerp(damp,Mathf.Pow(damp,.78f),s*spring)+force*(SimDt*SimDt);
                    previous[k]=p;
                }
                for(int it=0;it<12;it++){
                    for(int j=0;j<links.Length;j++){
                        var l=links[j];Vector2 delta=position[l.b]-position[l.a];
                        float len=delta.magnitude;
                        float rest=l.distance*widthScale;
                        if(len<.00001f)continue;
                                                float row=Mathf.Min(l.a,l.b)/Across/(rows-1f);
                                                bool cross=l.a/Across==l.b/Across;
                                                bool diagonal=!cross&&(l.a%Across!=l.b%Across);
                        bool bend=l.b-l.a==2*Across;
                        if(SewnEdge>=0&&diagonal&&len<rest*.96f)continue;
                        // Crosswise compression is a fold, not a spring that shoves the hem back out.
                        float limit=rest*((len<rest&&cross)?Mathf.Lerp(.96f,.63f,Ease01(row/.65f)):1f);
                        if(cross&&len>=limit&&len<rest)continue;
                                                float give=bend?Mathf.Lerp(.68f,1.52f,spring):1f;
                        var shift=delta*((len-limit)/len)*(l.strength*give);
                        bool a=l.a<Across,b=l.b<Across;
                        if(!a)position[l.a]+=shift*(b?1f:.5f);
                        if(!b)position[l.b]-=shift*(a?1f:.5f);
                    }
                    for(int i=0;i<Across;i++)position[i]=Vector2.Lerp(oldGoal[i],goal[i],substep);
                    for(int i=Across;i<position.Length;i++){
                        float row=(float)(i/Across)/(rows-1);
                        // Guard the neck only; the hem remains free to rise and fold on landing.
                        float top=pin.y-(.045f+.27f*row)*widthScale;
                                                position[i].y=Mathf.Min(top,position[i].y);
                    }
                    if(grounded)for(int i=Across;i<position.Length;i++)
                        if(position[i].y<ground)position[i].y=ground;
                }
            }

            public float RearOverhang(float localRear)
            {
                float widest=0f;
                for(int r=0;r<smoothed.Length/Across;r++){
                    int k=r*Across;float edge=smoothed[k+Across-1].x;
                    for(int i=0;i<Across-1;i++)widest=Mathf.Max(widest,(smoothed[k+i].x-edge)*localRear);
                }
                return widest;
            }

            public float TipTrail(Vector2 anchor,float face) => (position[(rows-1)*Across+2].x-anchor.x)*face;
            public bool Covers(Vector2 p,float beforeZ)
            {
                static float Edge(Vector2 a,Vector2 b,Vector2 x)=>(b.x-a.x)*(x.y-a.y)-(b.y-a.y)*(x.x-a.x);
                bool Triangle(Vector3 a,Vector3 b,Vector3 c){
                                        float d=Edge(a,b,c);
                    if(Mathf.Abs(d)<.000001f)return false;
                    float x=Edge(b,c,p)/d,y=Edge(c,a,p)/d,z=Edge(a,b,p)/d;
                    return x>=0f&&y>=0f&&z>=0f&&x*a.z+y*b.z+z*c.z<beforeZ;
                }
                for(int r=0;r<smoothed.Length/Across-1;r++)for(int i=0;i<Across-1;i++){
                    int k=r*Across+i;
                    if(Triangle(smoothed[k],smoothed[k+Across],smoothed[k+1])
                       ||Triangle(smoothed[k+1],smoothed[k+Across],smoothed[k+Across+1]))return true;
                }
                return false;
            }

            public void Draw(Transform space,float profile,float face,Panel lining,float pitch)
            {
                float scale=Mathf.Abs(space.lossyScale.y);
                for(int i=0;i<posed.Length;i++){
                    Vector2 sample=position[i];
                    if(ribbon){
                        int row=i/Across,col=i%Across,start=row*Across,mid=start+2;
                        Vector2 tangent=position[Mathf.Min(position.Length-1-Across/2,mid+Across)]-position[Mathf.Max(2,mid-Across)];
                        if(tangent.sqrMagnitude>.000001f){
                            tangent.Normalize();
                            Vector2 perpendicular=new Vector2(-tangent.y,tangent.x);
                            
                            float width=Vector2.Distance(cut[start],cut[start+Across-1])*scale;
                            sample=position[mid]+perpendicular*width*Mathf.Cos(roll[row])*((col-2f)/(Across-1f));
                        }
                    }
                                        Vector3 p;
                    if(ribbon){
                        p=space.InverseTransformPoint(sample);
                        p.z=z+.12f*Mathf.Sin(roll[i/Across])*(i%Across-2)/4f;
                    }else{
                        int row=i/Across,col=i%Across,start=row*Across;
                        float t=row/(rows-1f),u=col/(Across-1f);
                        float left=lining.cut[start].x,right=lining.cut[start+Across-1].x;
                        float radius=(right-left)*.50f,center=(left+right)*.50f;
                        // Shared three-dimensional cross-section: each strip owns an arc of
                        // the same open shell and both sides share the sewn edge angles.
                                                // The close panel turns through to the rear tangent. The seam
                        // stays sewn, but the darker return of the cloth is then inside it.
                        const float nearSeam=149f,farSeam=-105f,yaw=59f;
                        float angle=SewnEdge==Across-1?Mathf.Lerp(9f,nearSeam,u):
                                    SewnEdge==0?Mathf.Lerp(farSeam,-9f,u):Mathf.Lerp(360f+farSeam,nearSeam,u);
                        angle=(angle-yaw*profile)*Mathf.Deg2Rad;
                        float shellX=center+radius*Mathf.Sin(angle);
                        float shellZ=.06f-(.27f+.21f*Ease01(t/.62f))*Mathf.Cos(angle);
                        float wrap=Ease01(profile);
                        float fromSeam=SewnEdge<0?0f:Mathf.Abs(col-SewnEdge)/(Across-1f);
                        float frontOverlap=SewnEdge==Across-1
                            ?.10f*fromSeam*Ease01(t/.31f)*(1f-.42f*Ease01((t-.75f)/.25f)):0f;
                        float shift=Mathf.Lerp(-frontOverlap,shellX-cut[i].x,wrap);
                        sample.x+=face*scale*shift*Mathf.Cos(pitch);
                                                sample.y+=scale*shift*Mathf.Sin(pitch);
                        if(SewnEdge<0&&col<Across-1){
                            // When the view is side-on, a folding lining must not stick
                            // outside the near seam even if its particles drift farther.
                            float edgeShift=wrap*(center+radius*Mathf.Sin((nearSeam-yaw*profile)*Mathf.Deg2Rad)-right);
                            float edgeX=position[start+Across-1].x+face*scale*edgeShift*Mathf.Cos(pitch);
                            float protrusion=Mathf.Max(0f,(sample.x-edgeX)*face);
                            sample.x-=face*protrusion*Ease01((profile-.57f)/.38f);
                        }
                        p=space.InverseTransformPoint(sample);
                        float baseDepth=z+.008f*(col-2);
                        if(SewnEdge>=0&&fromSeam<=.25f)
                            baseDepth=Mathf.Lerp(SewnDepth,baseDepth,fromSeam*3.56f);
                        p.z=Mathf.Lerp(baseDepth,shellZ,wrap);
                    }
                    posed[i]=p;
                }
                {
                    const int sub=RenderSubdiv;
                    if(!ribbon)for(int i=0;i<capeTint.Length;i++){
                        int col=i%Across,a=i-(col>0?1:0),b=i+(col<Across-1?1:0);
                        float nominal=(cut[b]-cut[a]).magnitude*scale;
                        float compress=1f-Mathf.Clamp01((position[b]-position[a]).magnitude/Mathf.Max(.001f,nominal));
                        Color32 baseColor=capeBase[i];
                        float light=1f-compress*(col%2==0?.33f:.05f);
                        capeTint[i]=new Color32((byte)(baseColor.r*light),(byte)(baseColor.g*light),(byte)(baseColor.b*light),255);
                    }
                    for(int r=0;r<smoothed.Length/Across;r++)for(int col=0;col<Across;col++){
                        int a=r/sub,i=a*Across+col;
                        Vector3 p=posed[Mathf.Max(0,a-1)*Across+col],q=posed[i],
                                j=posed[Mathf.Min(rows-1,a+1)*Across+col],k=posed[Mathf.Min(rows-1,a+2)*Across+col];
                        float t=(r%sub)/(float)sub;
                                                smoothed[r*Across+col]=(!ribbon&&a>=rows-2)
                            ?Vector3.Lerp(q,j,t)
                            :.5f*((2f*q)+(-p+j)*t+(2f*p-5f*q+4f*j-k)*t*t+(-p+3f*q-3f*j+k)*t*t*t);
                        if(!ribbon)smoothCapeTint[r*Across+col]=(Color32)Color.Lerp(capeTint[i],capeTint[Mathf.Min(rows-1,a+1)*Across+col],t);
                    }
                    mesh.vertices=smoothed;
                    if(!ribbon)mesh.colors32=smoothCapeTint;
                }
                mesh.RecalculateBounds();
            }
            public void LimitSewnStretch(float scale,bool back)
            {
                bool Pinned(int i)=>i<Across||(back?(i%Across==0||i%Across==Across-1):i%Across==SewnEdge);
                for(int n=0;n<9;n++)foreach(var l in links){
                    if(l.strength<=.85f)continue;
                    bool a=Pinned(l.a),b=Pinned(l.b);
                    if(a&&b)continue;
                    Vector2 d=position[l.b]-position[l.a];
                    float len=d.magnitude,cap=l.distance*scale*1.21f;
                    if(len<=cap||len<.00001f)continue;
                    var repair=d*((len-cap)/len);
                    if(!a){var shift=repair*(b?1f:.5f);position[l.a]+=shift;previous[l.a]+=shift;}
                    if(!b){var shift=repair*(a?1f:.5f);position[l.b]-=shift;previous[l.b]-=shift;}
                }
            }

            public float Stretch(float scale)
            {
                float stretch=1f;
                if(ribbon){
                    for(int r=1;r<rows;r++){
                        int b=r*Across+2,a=b-Across;
                        stretch=Mathf.Max(stretch,(position[b]-position[a]).magnitude/
                            Mathf.Max(.001f,(cut[b]-cut[a]).magnitude*scale));
                    }
                    return stretch;
                }
                foreach(var l in links)if(l.strength>.85f)
                    stretch=Mathf.Max(stretch,Vector2.Distance(position[l.a],position[l.b])/Mathf.Max(.001f,l.distance*scale));
                return stretch;
            }
        }

        Vector2 V(float x,float y) => new Vector2(x,y);
        static Color32 C(int r,int g,int b)=>new Color32((byte)r,(byte)g,(byte)b,255);
        void Init()
        {
            if(ready)return;
            rig=flow.rig;
            if(!clothInk)throw new System.InvalidOperationException("Cloth material is not assigned.");
            ink=clothInk;
            Panel Add(string name,Vector2[] a,Vector2[] b,Color32 shadow,Color32 light,float z,float drag,float gravity,bool ribbon=false,bool secondary=false){
                var p=new Panel(rig.space,ink,name,a,b,shadow,light,z,drag,gravity,ribbon,secondary);cloth.Add(p);return p;
            }
            Add("Cloak • dark lining",
                new[]{V(-.25f,-.018f),V(-.32f,-.18f),V(-.36f,-.37f),V(-.37f,-.57f),V(-.39f,-.76f),V(-.42f,-.94f),V(-.48f,-1.13f)},
                new[]{V(.185f,.020f),V(.30f,-.15f),V(.355f,-.36f),V(.428f,-.54f),V(.49f,-.73f),V(.56f,-.94f),V(.61f,-1.21f)},
                C(26,35,34),C(47,58,53),.31f,4.85f,5.2f);
            Add("Cloak • far curtain",
                new[]{V(-.25f,-.018f),V(-.32f,-.18f),V(-.36f,-.37f),V(-.37f,-.57f),V(-.39f,-.76f),V(-.42f,-.94f),V(-.48f,-1.13f)},
                new[]{V(-.035f,.020f),V(-.086f,-.17f),V(-.103f,-.36f),V(-.140f,-.56f),V(-.185f,-.75f),V(-.22f,-.93f),V(-.24f,-1.12f)},
                C(36,48,46),C(73,88,79),-.118f,4.45f,5.5f);
            Add("Cloak • near curtain",
                new[]{V(-.065f,.025f),V(-.070f,-.17f),V(-.078f,-.37f),V(-.027f,-.54f),V(.010f,-.74f),V(.047f,-.93f),V(.078f,-1.13f)},
                new[]{V(.185f,.020f),V(.30f,-.15f),V(.355f,-.36f),V(.428f,-.54f),V(.49f,-.73f),V(.56f,-.94f),V(.61f,-1.21f)},
                C(42,54,49),C(89,105,90),-.335f,4.20f,5.75f);
            cloth[1].SewnEdge=0;cloth[1].SewnDepth=cloth[0].z-.016f;
            cloth[2].SewnEdge=Across-1;cloth[2].SewnDepth=cloth[0].z+.016f;
            Add("Scarf - broad silk ribbon",
                new[]{V(.025f,.08f),V(.26f,.165f),V(.48f,.226f),V(.72f,.270f),V(.97f,.306f),V(1.22f,.342f),V(1.47f,.345f),V(1.72f,.320f),V(1.95f,.27f)},
                new[]{V(.025f,-.05f),V(.26f,-.055f),V(.48f,-.092f),V(.72f,-.125f),V(.97f,-.111f),V(1.22f,-.086f),V(1.47f,-.047f),V(1.72f,.004f),V(1.87f,.150f)},
                C(120,58,39),C(217,133,81),.30f,2.9f,0f,true);
            Add("Scarf - short ember ribbon",
                new[]{V(.025f,.033f),V(.23f,.053f),V(.44f,.083f),V(.66f,.088f),V(.87f,.090f),V(1.09f,.090f),V(1.30f,.065f),V(1.51f,.049f)},
                new[]{V(.025f,-.076f),V(.23f,-.138f),V(.44f,-.185f),V(.66f,-.217f),V(.87f,-.236f),V(1.09f,-.213f),V(1.30f,-.157f),V(1.44f,-.052f)},
                C(97,48,36),C(184,103,63),.39f,3.25f,0f,true,true);
            var tie=new GameObject("Scarf • collar fold");tie.transform.SetParent(rig.space,false);
            collarMesh=new Mesh{name="Scarf collar fold"};collarMesh.MarkDynamic();
            tie.AddComponent<MeshFilter>().sharedMesh=collarMesh;
            collar=tie.AddComponent<MeshRenderer>();collar.sharedMaterial=ink;
            ready=true;
        }

        void SetGoals(Panel p,Vector2 anchor,float face,float scale,float angle)
        {
            float s=Mathf.Sin(angle),c=Mathf.Cos(angle);
            for(int i=0;i<p.cut.Length;i++){
                Vector2 q=p.cut[i];p.oldGoal[i]=p.goal[i];
                p.goal[i]=p.ribbon&&i<Across
                    ?anchor+new Vector2(0f,q.y)*scale
                    :anchor+new Vector2(face*(q.x*c-q.y*s),q.x*s+q.y*c)*scale;
            }
        }

        void StitchCape(float scale)
        {
            var back=cloth[0];CapeSeamError=0f;
            for(int side=0;side<2;side++){
                var front=cloth[side+1];int edge=front.SewnEdge;
                for(int r=0;r<back.rows;r++){
                    int k=r*Across+edge;
                    var joint=(back.position[k]+front.position[k])*.5f;
                    var velocity=((back.position[k]-back.previous[k])+(front.position[k]-front.previous[k]))*.5f;
                    back.position[k]=front.position[k]=joint;
                    back.previous[k]=front.previous[k]=joint-velocity;
                    CapeSeamError=Mathf.Max(CapeSeamError,Vector2.Distance(back.position[k],front.position[k]));
                }
            }
            for(int i=0;i<3;i++)cloth[i].LimitSewnStretch(scale,i==0);
        }

        static float Ease01(float t){t=Mathf.Clamp01(t);return t*t*(3f-2f*t);}

        void DrawArm(int side,float reveal)
        {
            for(int j=0;j<3;j++){
                if(!armArt[side,j]){
                    Transform skin=rig.skins[j==0?1:0].transform;
                    var node=skin.Find(ArmNames[side]+(j==2?" (drawn contour)":""));
                    if(!node)continue;
                    var r=node.GetComponent<Renderer>();if(!r)continue;
                    armArt[side,j]=r;armDepth[side,j]=node.localPosition.z;
                }
                var draw=armArt[side,j];
                // An arm underneath a garment cannot punch through its 2D silhouette.
                // Reveal still draws the original rig when requested, not a second set of arms.
                                bool travelling=flow.Motion=="Run"||flow.Motion=="Air"||flow.Motion=="Land"||flow.Motion=="Dash"||flow.Motion=="GrappleRelease";
                float grip=flow.WallContactWeight*(side==0?.97f:.57f);
                reveal=Mathf.Max(reveal,grip);
                if(side==0)reveal=Mathf.Max(reveal,flow.GrappleReveal);
                reveal=Mathf.Max(reveal,flow.ActionHands*(side==0?1f:.82f));
                draw.forceRenderingOff=visible&&!travelling&&reveal<.34f;
                var p=draw.transform.localPosition;
                                float beneath=side==0?.070f:.052f;
                p.z=armDepth[side,j]+(visible?Mathf.Lerp(beneath,side==0?-.47f:-.54f,reveal):0f);
                draw.transform.localPosition=p;
            }
        }
        static readonly Vector2[] tieCut={new Vector2(-.24f,.105f),new Vector2(-.09f,.142f),new Vector2(.115f,.131f),
            new Vector2(.218f,.088f),new Vector2(.224f,.004f),new Vector2(.136f,-.056f),new Vector2(-.040f,-.090f),
            new Vector2(-.212f,-.056f),new Vector2(-.263f,.018f),new Vector2(-.018f,.033f)};
        static readonly int[] tieTris={9,0,1,9,1,2,9,2,3,9,3,4,9,4,5,9,5,6,9,6,7,9,7,8,9,8,0};
        readonly Vector3[] tiePos=new Vector3[tieCut.Length];
        readonly Color32[] tieColor={C(139,77,52),C(192,125,83),C(166,99,66),C(141,77,53),C(98,49,38),
            C(111,55,41),C(133,66,45),C(143,73,50),C(153,89,61),C(174,100,63)};
        bool collarReady;
        void DrawCollar(Vector2 anchor,float face,float scale,float angle){
            float s=Mathf.Sin(angle),c=Mathf.Cos(angle);
            for(int i=0;i<tieCut.Length;i++){
                var q=tieCut[i];var w=anchor+scale*new Vector2(face*(q.x*c-q.y*s),q.x*s+q.y*c);
                var p=rig.space.InverseTransformPoint(w);p.z=-.367f;tiePos[i]=p;
            }
            collarMesh.vertices=tiePos;
            if(!collarReady){collarMesh.colors32=tieColor;collarMesh.SetTriangles(tieTris,0);collarReady=true;}
            collarMesh.RecalculateBounds();
        }

        Collider2D clothWall;
        Vector2 clothWallPoint,clothWallNormal;
        float clothWallMemory;

        void UpdateWall(SpiritMotionFrame motor,Vector2 anchor,float dt)
        {
            if(motor.OnWall&&motor.WallCollider&&motor.WallNormal.sqrMagnitude>.8f){
                clothWall=motor.WallCollider;
                clothWallPoint=clothWall.ClosestPoint(anchor);
                clothWallNormal=motor.WallNormal.normalized;
                clothWallMemory=.26f;
            }else clothWallMemory=Mathf.Max(0f,clothWallMemory-dt);
            if(clothWallMemory<=0f)clothWall=null;
        }

        void KeepClothOutsideWall()
        {
            if(!clothWall)return;
            const float edge=.013f;
            foreach(var p in cloth){
                for(int i=Across;i<p.position.Length;i++){
                    var v=p.position[i];
                    float distance=Vector2.Dot(v-clothWallPoint,clothWallNormal);
                    if(distance>=edge)continue;
                    var surface=v-clothWallNormal*distance;
                    if(!clothWall.OverlapPoint(surface-clothWallNormal*.032f))continue;
                    var velocity=v-p.previous[i];
                    float inward=Mathf.Min(0f,Vector2.Dot(velocity,clothWallNormal));
                    p.position[i]=surface+clothWallNormal*edge;
                    p.previous[i]=p.position[i]-(velocity-clothWallNormal*inward);
                }
            }
        }

        public void Tick(float delta)
        {
            if(!flow||!flow.rig||delta<=0f)return;
            Init();
            delta=Mathf.Min(delta,.05f);elapsed+=delta;
            var motor=flow.motor;Vector2 velocity=motor.WorldVelocity;
            Vector2 a=rig.bones[1].position,b=rig.bones[2].position;
            Vector2 anchor=Vector2.Lerp(a,b,.20f);
            UpdateWall(motor,anchor,delta);
            bool faceRight=rig.visual.localScale.x<0f;
            float face=faceRight?-1f:1f, scale=Mathf.Abs(rig.space.lossyScale.y);
            float lean=Mathf.Atan2((b.x-a.x)*face,b.y-a.y);
            
            if(!motor.Grounded||Mathf.Abs(velocity.x)>.27f)restAge=0f;
            else restAge=Mathf.Min(7f,restAge+delta);
            float calm=Ease01(restAge/7f);
            if(resetAt<0)calm=1f;
            bool seed=resetAt!=motor.Respawns||Vector2.Distance(anchor,priorAnchor)>1.30f;
            bool turn=priorFace!=face;
            if(seed){resetAt=motor.Respawns;restAge=7f;acc=0;}
            Vector2 previousAnchor=priorAnchor;
            Vector2 frameShift=anchor-previousAnchor;
            priorAnchor=anchor;priorFace=face;
            smoothAir=Vector2.Lerp(smoothAir,velocity,1f-Mathf.Exp(-7f*delta));
            var hit=Physics2D.Raycast(rig.transform.position+Vector3.up*.29f,Vector2.down,.65f,motor.terrain);
            floorPresent=motor.WorldUp&&hit.collider&&motor.Grounded;bestFloor=hit.point.y;
            for(int i=0;i<cloth.Count;i++){
                var p=cloth[i];
                SetGoals(p,anchor,face,scale,p.ribbon?lean*.14f:-lean*.41f);
                if(seed)p.Seed();
                else if(turn&&!p.ribbon){
                    // Keep the correct material face on a turn, while carrying some world-space momentum.
                    for(int k=0;k<p.position.Length;k++){
                        Vector2 vel=(p.position[k]-p.previous[k])*.50f;
                        p.position[k].x=anchor.x+previousAnchor.x-p.position[k].x;
                        p.position[k].y+=frameShift.y;
                        p.previous[k]=p.position[k]-vel;
                    }
                    for(int k=0;k<p.oldGoal.Length;k++)p.oldGoal[k]=p.goal[k];
                }else{
                    // Some motion propagates immediately through the weave; the residual is inertial.
                    for(int k=Across;k<p.position.Length;k++){
                        float u=(float)(k/Across)/(p.rows-1);
                        var follow=p.ribbon
                            ?new Vector2(frameShift.x*Mathf.Lerp(.43f,.04f,u),frameShift.y*Mathf.Lerp(.55f,.13f,u))
                            :new Vector2(frameShift.x*Mathf.Lerp(.78f,.11f,u),
                                               frameShift.y*Mathf.Lerp(.91f,.32f,u));
                        p.position[k]+=follow;p.previous[k]+=follow;
                    }
                }
            }
            acc+=delta;int steps=Mathf.Min(6,Mathf.FloorToInt(acc/SimDt));
            Vector2 wake=new Vector2(-smoothAir.x*.46f,-smoothAir.y*.24f);
            for(int step=0;step<steps;step++){
              foreach(var p in cloth){
                Vector2 drag=p.ribbon
                    ?new Vector2(wake.x*.87f+face*(.45f+2.6f*calm),
                                 wake.y*.51f)
                    :
                    new Vector2(wake.x*1.52f+face*(.26f+.61f*flow.GlideLift),wake.y*(wake.y>0f?2.45f:.86f)+1.2f*flow.GlideLift);
                float blend=(step+1f)/steps;
                p.Solve(scale,calm,drag,bestFloor+(p.ribbon?.20f:.12f)*scale,floorPresent,
                    seed||turn?anchor:Vector2.Lerp(previousAnchor,anchor,blend),face,blend,elapsed-(steps-1-step)*SimDt,capeSpring);
            }
                          StitchCape(scale);
            }
            if(steps==0)StitchCape(scale);
            KeepClothOutsideWall();
            acc-=steps*SimDt;
            if(shown!=visible||seed){
                shown=visible;collar.enabled=visible;
                foreach(var p in cloth)p.renderer.enabled=visible;
            }
                                    if(seed){CapeProfile=flow.ProfileAmount;capeViewVelocity=0f;}
            else CapeProfile=Mathf.SmoothDamp(CapeProfile,flow.ProfileAmount,ref capeViewVelocity,
                flow.ProfileAmount>CapeProfile?.071f:.088f,8.5f,delta);
            for(int i=0;i<cloth.Count;i++)cloth[i].Draw(rig.space,CapeProfile,face,cloth[0],-lean*.41f);
                        float rear=Mathf.Sign(rig.space.InverseTransformVector(Vector3.right*face).x);
            RearLiningOverhang=cloth[0].RearOverhang(rear);
            DrawCollar(anchor,face,scale,-lean*.96f);
            NearHandReveal=Mathf.MoveTowards(NearHandReveal,visible?Ease01((flow.ArmActionWeight(SpiritArmSide.Near)-.26f)/.58f):0f,delta*9f);
            FarHandReveal=Mathf.MoveTowards(FarHandReveal,visible?Ease01((flow.ArmActionWeight(SpiritArmSide.Far)-.26f)/.58f):0f,delta*9f);
            DrawArm(0,NearHandReveal);DrawArm(1,FarHandReveal);
            HemTrail=cloth[2].TipTrail(anchor,face);
            ScarfTrail=cloth[3].TipTrail(anchor,face);
            ScarfTip=cloth[3].position[(cloth[3].rows-1)*Across+2];
            ScarfLift=ScarfTip.y-anchor.y;
            SecondScarfTip=cloth[4].position[(cloth[4].rows-1)*Across+2];
            SecondScarfTrail=cloth[4].TipTrail(anchor,face);
            ScarfFacing=face;
            ScarfFold=cloth[3].MidFold;
            int hem=(cloth[1].rows-1)*Across;
            CurtainGap=(cloth[2].position[hem].x-cloth[1].position[hem+Across-1].x)*face;
            MaxStretch=1f;foreach(var p in cloth)MaxStretch=Mathf.Max(MaxStretch,p.Stretch(scale));
        }

        void OnDestroy(){
            foreach(var p in cloth)if(p.mesh)Destroy(p.mesh);
                        if(collarMesh)Destroy(collarMesh);
            for(int side=0;side<2;side++)for(int j=0;j<3;j++){
                var r=armArt[side,j];if(!r)continue;
                r.forceRenderingOff=false;
                var p=r.transform.localPosition;p.z=armDepth[side,j];r.transform.localPosition=p;
            }
        }
    }
}
