
using System;
using UnityEngine;
namespace ForestSpiritFresh
{
    [Serializable] public sealed class SpiritData { public ViewData[] views; public SampleData[] samples; }
    [Serializable] public sealed class ViewData { public BoneData[] joints; public PartData[] parts; }
    [Serializable] public sealed class BoneData { public string name;public int parent;public float x,y,z; public Vector3 Pos=>new Vector3(x,y,z); }
    [Serializable] public sealed class PartData { public string name; public float[] verts,uv,mix; public int[] tris,rgba,ids; public int tex; }
    [Serializable] public sealed class SampleData { public string name,reference; public int col,row; public float floor,air; public float[] points; public Vector2 P(int j)=>new Vector2(points[2*j],-points[2*j+1]); }

    [DisallowMultipleComponent]
    public sealed class SpiritRig2D:MonoBehaviour
    {
        public TextAsset rigData;
        public Transform visual,space;
        public Transform[] bones,targets,poles;
        public GameObject[] skins;
        public bool liveIK=true, dynamicEars=true;
        public float earStiffness=112f,earDamping=13.7f;
        public AnimationCurve BendCorrection=AnimationCurve.EaseInOut(0,0,1,1);
        public int CurrentView{get;private set;}
        public int CurrentPose{get;private set;}=-1;
        public float PeakEarAngle{get;private set;}
        public float MaxTargetError{get;private set;}
        public string[] PoseNames {get { Setup();var a=new string[data.samples.Length+2];a[0]="Profile bind";a[1]="Idle 3/4";for(int i=0;i<data.samples.Length;i++)a[i+2]=data.samples[i].name;return a;}}
        SpiritData data;
        readonly float[] tipAngle=new float[4],ear=new float[8],swingSpeed=new float[8],earRest=new float[8];
        readonly Vector2[] solvePoints=new Vector2[4];
        Vector2 priorVel;
        Vector3 priorOrigin;
        float priorHead;
        bool seeded;
        static readonly int[] U={9,12,15,18},M={10,13,16,19},E={11,14,17,20},Ear={3,4,5,21,6,7,8,22};
        static Vector2 P(Vector3 a)=>new Vector2(a.x,a.y);
        static Vector2 Unit(Vector2 a)=>a.sqrMagnitude>1e-8f?a.normalized:Vector2.down;
        static float Ang(Vector2 a,Vector2 b)=>Vector2.SignedAngle(a,b);
        static Vector2 Rot(Vector2 p,float d){float x=d*Mathf.Deg2Rad,c=Mathf.Cos(x),s=Mathf.Sin(x);return new Vector2(c*p.x-s*p.y,s*p.x+c*p.y);}
        static Quaternion Z(float d)=>Quaternion.Euler(0,0,d);
        void Awake(){Setup();SetSample(-1);}
        void Setup(){if(data==null)data=JsonUtility.FromJson<SpiritData>(rigData.text);}
        BoneData[] J=>data.views[CurrentView].joints;
        Vector2 Rest(int i)=>P(J[i].Pos);
        public Vector3 ProfileRest(int i){Setup();return data.views[0].joints[i].Pos;}
        Vector2 Point(Transform t)=>P(space.InverseTransformPoint(t.position));
        float ParentAngle(Transform t)
        {
            float a=0;
            while(t&&t!=space){a+=Mathf.DeltaAngle(0f,t.localEulerAngles.z);t=t.parent;}
            return a;
        }
        void Angle(Transform t,float d){t.localRotation=Z(d-ParentAngle(t.parent));}
        void Position(Transform t,Vector2 p,float z=0f){t.position=space.TransformPoint(new Vector3(p.x,p.y,z));}
        public void FaceRight(bool value)
        {
            var s=visual.localScale;float x=value?-1f:1f;
            if(s.x==x)return;
            s.x=x;visual.localScale=s;seeded=false;
        }
        void Bind(int view)
        {
            CurrentView=view;space.localPosition=Vector3.zero;
            for(int i=0;i<skins.Length;i++)skins[i].SetActive(i==view);
            for(int i=0;i<bones.Length;i++){
                var j=J[i];bones[i].localPosition=j.Pos-(j.parent>=0?J[j.parent].Pos:Vector3.zero);bones[i].localRotation=Quaternion.identity;
            }
            for(int i=0;i<4;i++){Position(targets[i],Rest(E[i]));Position(poles[i],Rest(M[i]));tipAngle[i]=0;targets[i].localRotation=Quaternion.identity;}
            Array.Clear(earRest,0,earRest.Length);Array.Clear(ear,0,ear.Length);Array.Clear(swingSpeed,0,swingSpeed.Length);seeded=false;
        }
        public void SetSample(int sample)
        {
            Setup();CurrentPose=sample;
            if(sample<0){Bind(sample==-2?1:0);Solve();return;}
            Bind(0);
            var p=data.samples[Mathf.Clamp(sample,0,data.samples.Length-1)];
            var hip=p.P(0);var chest=p.P(1);var neck=p.P(2);var nose=p.P(3);
            float lean=Ang(Rest(1)-Rest(0),chest-hip);
            Angle(bones[0],lean*.83f);
            Angle(bones[1],lean*.63f);
            Angle(bones[2],Mathf.Clamp(Ang(new Vector2(-1,-.034f),nose-neck),-24f,23f)*.85f);
            for(int i=0;i<4;i++)
            {
                bool leg=i<2;
                int m=leg?(i==0?4:7):(i==2?11:14);
                int o=leg?0:m-1;
                Vector2 a=Point(bones[U[i]]);
                Vector2 b=a+Unit(p.P(m)-p.P(o))*Vector2.Distance(Rest(M[i]),Rest(U[i]));
                Vector2 c=b+Unit(p.P(m+1)-p.P(m))*Vector2.Distance(Rest(E[i]),Rest(M[i]));
                Position(targets[i],c);
                Position(poles[i],b);
                tipAngle[i]=leg?Mathf.Clamp(Ang(new Vector2(-1f,-.60f),p.P(m+2)-p.P(m+1)),-69,72):
                    Mathf.Clamp(Ang(Vector2.down,c-b),-122,122)*.90f;
                targets[i].localRotation=Z(tipAngle[i]);
            }
            float head=ParentAngle(bones[2]);
            float drag=Mathf.Clamp(lean*.22f,-8f,16f);
            if(sample==7)drag=-14f; if(sample==8||sample==9)drag=8f;
            earRest[0]=drag;earRest[4]=drag*.85f;
            for(int i=0;i<Ear.Length;i++)bones[Ear[i]].localRotation=Z(earRest[i]);
            Solve();
            float sole=float.MaxValue;
            for(int i=0;i<2;i++)
            {
                var a=Point(bones[E[i]]);
                foreach(var q in new[]{new Vector2(-.183f,-.150f),new Vector2(.052f,-.138f),new Vector2(-.052f,-.157f)})
                    sole=Mathf.Min(sole,a.y+Rot(q,tipAngle[i]).y);
            }
            space.localPosition=new Vector3(0,-sole+p.air+.01f,0);
        }

        // Reference joint directions onto fixed-length limb bones. No position-scaling of limbs.
        public void SetReferenceRun(int frame)
        {
            Setup();Bind(0);CurrentPose=100+frame;
            var hip=SpiritRunReference.P(frame,0);
            var collar=SpiritRunReference.P(frame,7);
            float lean=Mathf.Clamp(Ang(Vector2.up,collar-hip)+8f,7f,25f);
            Angle(bones[0],lean*.58f);
            Angle(bones[1],lean*.97f);
            Angle(bones[2],2.5f+Mathf.Sin((frame+.6f)*Mathf.PI/3)*3.2f);
            for(int i=0;i<2;i++)
            {
                int k=1+3*i;
                var knee=SpiritRunReference.P(frame,k);
                var ankle=SpiritRunReference.P(frame,k+1);
                var toes=SpiritRunReference.P(frame,k+2);
                Angle(bones[U[i]],Ang(Rest(M[i])-Rest(U[i]),knee-hip));
                Angle(bones[M[i]],Ang(Rest(E[i])-Rest(M[i]),ankle-knee));
                Angle(bones[E[i]],Mathf.Clamp(Ang(new Vector2(-.83f,-.56f),toes-ankle),-105,112));
            }
            // Upper arm swings opposite its thigh; elbow stays smoothly curled, wrist follows forearm.
            for(int i=2;i<4;i++)
            {
                int j=i-2;
                float swing=Mathf.Cos((frame-.42f)*Mathf.PI/6)*(j==0?1f:-1f);
                float upper=10f+43f*swing+lean*.12f;
                float elbow=-(79f-13f*swing);
                var upperRest=Rest(M[i])-Rest(U[i]);
                var lowerRest=Rest(E[i])-Rest(M[i]);
                Angle(bones[U[i]],upper-Ang(Vector2.down,upperRest));
                Angle(bones[M[i]],upper+elbow-Ang(Vector2.down,lowerRest));
                Angle(bones[E[i]],upper+elbow-Ang(Vector2.down,lowerRest)+3f);
            }
            for(int i=0;i<4;i++){
                Position(targets[i],Point(bones[E[i]]));Position(poles[i],Point(bones[M[i]]));
                targets[i].localRotation=Z(ParentAngle(bones[E[i]]));
            }
            // Let the spring drive the ears. Small keyed tilt only, kept in the same profile.
            earRest[0]=1.7f;earRest[4]=1.35f;
            bones[3].localRotation=Z(earRest[0]);bones[6].localRotation=Z(earRest[4]);
            space.localPosition=new Vector3(0,ReferenceFloorOffset()+SpiritRunReference.Air(frame),0);
        }
        public void SetJumpArtwork(int key)
        {
            // Angles are in the left-facing drawing plane, not in elbow-local space.
            // Neither airborne hand swings back through the torso.
            SetSample(key==15?9:key==16?7:key);
            void Arm(int i,float upper,float fore,float wrist){
                float a=upper-Ang(Vector2.down,Rest(M[i])-Rest(U[i]));
                float b=fore-Ang(Vector2.down,Rest(E[i])-Rest(M[i]));
                Angle(bones[U[i]],a);Angle(bones[M[i]],b);Angle(bones[E[i]],b+wrist);
            }
            void Leg(int i,float upper,float shin,float feet){
                Angle(bones[U[i]],upper-Ang(Vector2.down,Rest(M[i])-Rest(U[i])));
                Angle(bones[M[i]],shin-Ang(Vector2.down,Rest(E[i])-Rest(M[i])));
                Angle(bones[E[i]],feet);
            }
            switch(key){
                case 6: // shallow preload; most of the starting pose is inherited from locomotion
                    Arm(2,27,-35,-6);Arm(3,36,-21,-5);break;
                case 16: // trailing ankle and hip extend; the leading knee starts the lift
                    Leg(0,25,26,38);Leg(1,-37,17,14);
                    Arm(2,-57,-105,10);Arm(3,-5,-69,5);break;
                case 7:
                    Arm(2,-49,-101,9);Arm(3,3,-63,5);break;
                case 8:
                    Arm(2,-27,-73,9);Arm(3,15,-42,4);break;
                case 9:
                    Arm(2,-11,-47,7);Arm(3,16,-32,7);break;
                case 15: // ankles reach toward ground; knees still have travel to absorb the impact
                    Leg(0,5,16,2);Leg(1,-21,6,-3);
                    Arm(2,-12,-45,8);Arm(3,19,-28,6);break;
                case 10:
                    Arm(2,-24,-65,9);Arm(3,12,-35,3);break;
            }
            var p=space.localPosition;
            p.y=key==8?-.30f:key==6?ReferenceFloorOffset():key==10?ReferenceFloorOffset():key==15?ReferenceFloorOffset():-.10f;
            space.localPosition=p;
        }

        public void SetDashPose(bool extend)
        {
            SetReferenceRun(5);
            // Separate blocked silhouettes: a folded launch and a low spear-like glide.
            Angle(bones[0],extend?43f:28f);
            Angle(bones[1],extend?58f:41f);
            Angle(bones[2],extend?-5f:1f);
            bones[3].localRotation=Z(extend?-16f:-9f);
            bones[6].localRotation=Z(extend?-12f:-7f);
            void Limb(int i,float upper,float lower,float tip){
                Angle(bones[U[i]],upper-Ang(Vector2.down,Rest(M[i])-Rest(U[i])));
                Angle(bones[M[i]],lower-Ang(Vector2.down,Rest(E[i])-Rest(M[i])));
                Angle(bones[E[i]],tip);
            }
            if(extend){
                Limb(0,13,72,78);Limb(1,63,76,82);
                Limb(2,62,47,45);Limb(3,77,65,58);
            }else{
                Limb(0,-29,75,71);Limb(1,44,74,66);
                Limb(2,56,8,24);Limb(3,68,31,34);
            }
            space.localPosition=new Vector3(0,ReferenceFloorOffset()+.045f,0);
        }
        static readonly Vector2 RunFootContact=new Vector2(-.091f,-.163f);
        public Vector2 ContactPoint(int leg)=>bones[E[leg]].TransformPoint(RunFootContact);
        public float SoleY(int leg){
            var foot=bones[E[leg]];
            float a=foot.TransformPoint(new Vector2(-.224f,-.130f)).y;
            float b=foot.TransformPoint(new Vector2(.078f,-.119f)).y;
            float c=foot.TransformPoint(new Vector2(-.082f,-.170f)).y;
            return Mathf.Min(Mathf.Min(a,b),c);
        }
        public void CorrectContactX(int leg,float correction)=>CorrectContact(leg,new Vector2(correction,0f));
        public void CorrectContact(int leg,Vector2 correction,int poleSide=0,float maxBendDelta=180f)
        {
            // Fixed segment lengths. Choose the same knee side as the authored pose.
            var hip=bones[U[leg]];var knee=bones[M[leg]];var ankle=bones[E[leg]];
            Vector2 a=Point(hip),b=Point(knee),c=Point(ankle);
            float l=Vector2.Distance(a,b),r=Vector2.Distance(b,c);
            Vector2 goal=Point(ankle)+P(space.InverseTransformVector(new Vector3(correction.x,correction.y,0f)));
            Vector2 v=Unit(goal-a),ort=new Vector2(-v.y,v.x);
            float d=Mathf.Clamp(Vector2.Distance(a,goal),Mathf.Abs(l-r)+.0001f,l+r-.002f);
            float proj=(l*l+d*d-r*r)/(2*d);
            float side=poleSide==0?(Vector2.Dot(b-a,ort)>=0f?1f:-1f):poleSide;
            Vector2 bend=a+v*proj+ort*side*Mathf.Sqrt(Mathf.Max(0,l*l-proj*proj));
            float ankleAngle=ParentAngle(ankle);
            float thighBefore=ParentAngle(hip),shinBefore=ParentAngle(knee);
            float thighDelta=Ang(b-a,bend-a),shinDelta=Ang(c-b,a+v*d-bend);
            float maxDelta=Mathf.Max(Mathf.Abs(thighDelta),Mathf.Abs(shinDelta-thighDelta));
            float blend=maxDelta>.0001f?Mathf.Min(1f,maxBendDelta/maxDelta):1f;
            Angle(hip,thighBefore+blend*thighDelta);
            Angle(knee,shinBefore+blend*shinDelta);
            Angle(ankle,ankleAngle);
        }
        public float PlaceWallContact(int limb,Vector2 contact,Vector2 sole,float angle,Vector2 pole,float weight)
        {
            var tip=bones[E[limb]];
            Angle(tip,Mathf.LerpAngle(ParentAngle(tip),angle,weight));
            var delta=contact-(Vector2)tip.TransformPoint(sole);
            Vector2 a=Point(bones[U[limb]]), v=Unit(Point(tip)+P(space.InverseTransformVector(delta))-a);
            Vector2 ort=new Vector2(-v.y,v.x);
            int bend=Vector2.Dot(pole-a,ort)>=0f?1:-1;
            CorrectContact(limb,delta*weight,bend);
            return Vector2.Distance(contact,tip.TransformPoint(sole));
        }
        public float ReferenceFloorOffset()
        {
            // Support from toe, heel and middle sole (shared by both motion directions).
            float sole=float.MaxValue;
            for(int i=0;i<2;i++)
            {
                var t=bones[E[i]];
                sole=Mathf.Min(sole,PointAt(t,new Vector2(-.224f,-.130f)).y);
                sole=Mathf.Min(sole,PointAt(t,new Vector2(.078f,-.119f)).y);
                sole=Mathf.Min(sole,PointAt(t,new Vector2(-.082f,-.170f)).y);
            }
            return -sole-.008f;
        }
        Vector2 PointAt(Transform b,Vector2 p)=>P(space.InverseTransformPoint(b.TransformPoint(p)));
        public void SetFootOrHandDirection(int i,float degrees){targets[i].localRotation=Z(degrees);tipAngle[i]=degrees;}
        public void Solve()
        {
            if(data==null)Setup();
            MaxTargetError=0f;
            for(int i=0;i<4;i++)
            {
                Vector2 a=Point(bones[U[i]]), goal=Point(targets[i]),pole=Point(poles[i]);
                float l=Vector2.Distance(Rest(M[i]),Rest(U[i])),r=Vector2.Distance(Rest(E[i]),Rest(M[i]));
                Vector2 v=Unit(goal-a);float d=Mathf.Clamp(Vector2.Distance(a,goal),Mathf.Abs(l-r)+.0001f,l+r-.0002f);
                Vector2 ort=new Vector2(-v.y,v.x);
                float sign=Vector2.Dot(pole-a,ort)>=0f?1f:-1f;
                float proj=(l*l+d*d-r*r)/(2*d);
                Vector2 q=a+v*proj+ort*sign*Mathf.Sqrt(Mathf.Max(0,l*l-proj*proj));
                Vector2 tip=a+v*d;
                Angle(bones[U[i]],Ang(Rest(M[i])-Rest(U[i]),q-a));
                Angle(bones[M[i]],Ang(Rest(E[i])-Rest(M[i]),tip-q));
                Angle(bones[E[i]],tipAngle[i]);
                Angle(bones[E[i]],Mathf.DeltaAngle(0f,targets[i].localEulerAngles.z));
                solvePoints[i]=tip;
                MaxTargetError=Mathf.Max(MaxTargetError,Vector2.Distance(Point(bones[E[i]]),tip));
            }
        }
        public bool SetAnimatedEarBase(int boneIndex,float angle)
        {
            int lane=boneIndex>=3&&boneIndex<=5?boneIndex-3:
                boneIndex>=6&&boneIndex<=8?boneIndex-2:boneIndex==21?3:boneIndex==22?7:-1;
            if(lane<0)return false;
            earRest[lane]=Mathf.DeltaAngle(0f,angle);
            return true;
        }
        public void NudgeEars(float kick)
        {
            for(int i=0;i<Ear.Length;i++)
            {
                int joint=i%4;
                if(joint!=0)swingSpeed[i]+=kick*(joint==1?.84f:joint==2?.59f:.34f)*(i<4?1f:.85f);
            }
        }
        public event Action EarsPosed;
        public void TickEars(float dt)
        {
            if(dt<=0f)return;
            var now=bones[2].position;
            var head=ParentAngle(bones[2]);
            if(!seeded){priorOrigin=now;priorHead=head;priorVel=Vector2.zero;seeded=true;}
            var vel=P(now-priorOrigin)/dt;
            var delta=Vector2.ClampMagnitude((vel-priorVel)/dt,48f);
            // The artwork points left in local space. Convert world motion before applying drag.
            float mirror=Mathf.Sign(visual.lossyScale.x);
            float dragX=mirror*(delta.x*1.03f+vel.x*5.45f);
            float drive=Mathf.Clamp(dragX+delta.y*.30f-Mathf.DeltaAngle(priorHead,head)/dt*.12f,-42f,42f);
            priorVel=vel;priorOrigin=now;priorHead=head;
            int n=Mathf.Max(1,Mathf.CeilToInt(dt/.011f));float h=dt/n;
            for(int k=0;k<n;k++)for(int i=0;i<Ear.Length;i++)
            {
                int joint=i%4;
                if(joint==0){ear[i]=swingSpeed[i]=0;continue;} // Base follows the keyed pose only.
                float follow=joint==1?.67f:joint==2?.38f:.23f;
                float target=drive*follow*(i<4?1f:.85f);
                if(joint>1)target+=ear[i-1]*.10f;
                float strength=joint==1?.33f:joint==2?.27f:.22f;
                float damping=joint==1?.88f:joint==2?.83f:.77f;
                swingSpeed[i]+=(target-ear[i])*earStiffness*strength*h;
                swingSpeed[i]*=Mathf.Exp(-earDamping*damping*h);
                float limit=joint==1?28f:joint==2?20f:15f;
                ear[i]=Mathf.Clamp(ear[i]+swingSpeed[i]*h,-limit,limit);
                PeakEarAngle=Mathf.Max(PeakEarAngle,Mathf.Abs(ear[i]));
            }
            for(int i=0;i<Ear.Length;i++)bones[Ear[i]].localRotation=Z(earRest[i]+(dynamicEars?ear[i]:0f));
            EarsPosed?.Invoke();
        }
        void LateUpdate()
        {
            if(liveIK)Solve();
            TickEars(Mathf.Min(Time.deltaTime,.05f));
        }
        void OnDrawGizmosSelected()
        {
            if(targets==null||poles==null)return;
            for(int i=0;i<targets.Length;i++)
            {
                if(!targets[i]||!poles[i])continue;
                Gizmos.color=i<2?Color.cyan:new Color(1,.63f,.25f);
                Gizmos.DrawWireSphere(targets[i].position,.065f);
                Gizmos.DrawWireSphere(poles[i].position,.042f);
            }
        }
    }

}