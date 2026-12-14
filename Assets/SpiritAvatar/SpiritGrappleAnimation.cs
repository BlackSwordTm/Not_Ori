using UnityEngine;

namespace ForestSpiritFresh
{
    // All coordinates for poses are in the left-facing artwork plane.
    internal sealed class SpiritGrappleAnimation
    {
        static readonly Vector2 Palm = new Vector2(0f,-.05f);
        float angle, tangent, follow;
        int reset, seenAttach;
        float age, releaseAge=1f;
        bool active;
        public int Facing { get; private set; } = 1;
        public float Reach => active ? E(0f,.103f,age) : 0f;
        public float Reveal => active ? 1f : (1f-Release)*.91f;
        public float Release => E(.022f,.233f,releaseAge);
        public bool Releasing => releaseAge<.233f;
        public bool Holding => active;
        public bool Catching => active && age<.139f;
        public Vector2 Grip { get; private set; }
        static float E(float a,float b,float t) => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));

        public bool Step(SpiritMotionFrame f,int normalFacing,float dt)
        {
            if(reset!=f.Respawns){
                reset=f.Respawns; active=false; releaseAge=1f;
            }
            bool started=f.Grappling&&(!active||seenAttach!=f.GrappleAttachCount);
            bool ended=active&&!f.Grappling;
            if(started){
                seenAttach=f.GrappleAttachCount;age=0f;
                angle=tangent=follow=0f;
                Facing=Mathf.Abs(f.GrappleDirection.x)>.17f?(f.GrappleDirection.x>0f?1:-1):normalFacing;
            }
            active=f.Grappling;
            releaseAge=active?1f:ended?0f:releaseAge+dt;
            if(!active)return ended;
            age+=dt;
            Vector2 toward=new Vector2(-f.GrappleDirection.x*Facing,f.GrappleDirection.y);
            // Do not mirror at the bottom of the swing. The whole figure follows the rope.
            float tilt=Vector2.SignedAngle(Vector2.up,toward);
            float cap=f.GrapplePull?82f:68f;
            angle=Mathf.LerpAngle(angle,Mathf.Clamp(tilt,-cap,cap),1f-Mathf.Exp(-16f*dt));
            Vector2 speed=new Vector2(-f.Velocity.x*Facing,f.Velocity.y);
            float side=Vector2.Dot(speed,new Vector2(-toward.y,toward.x));
            tangent=Mathf.Lerp(tangent,Mathf.Clamp(side/8f,-1f,1f),1f-Mathf.Exp(-10f*dt));
            follow=Mathf.Lerp(follow,Mathf.Clamp01(speed.magnitude/12f),1f-Mathf.Exp(-12f*dt));
            return false;
        }

        public void Body(float[] z,ref Vector3 root,bool pull)
        {
            float catchLoad=E(.02f,.063f,age)*(1f-E(.066f,.185f,age));
            float lag=tangent*(pull?6f:16f);
            root.x=.09f*tangent;
            root.y=-.14f*catchLoad+.06f*follow;
            z[0]=angle-lag;
            z[1]=lag*.65f+4f*catchLoad;
            z[2]=Mathf.Clamp(angle*.24f,-18f,18f)+lag*.23f;
            z[9]=(pull?18f:9f)-lag*.7f+12f*catchLoad;
            z[10]=(pull?-49f:-23f)-16f*follow-17f*catchLoad;
            z[11]=pull?16f:11f;
            z[12]=(pull?-5f:-14f)-lag*.43f;
            z[13]=(pull?-30f:-14f)-13f*follow-12f*catchLoad;
            z[14]=pull?12f:8f;
            // Shoulder leads the catch. Free arm counterbalances without crossing the face.
            z[15]=-149f; z[16]=-28f; z[17]=-5f;
            z[18]=(pull?24f:20f)+lag; z[19]=pull?-69f:-39f; z[20]=5f;
        }

        public void Place(SpiritRig2D rig,SpiritMotionFrame f)
        {
            Vector2 shoulder=rig.space.InverseTransformPoint(rig.bones[15].position);
            Vector2 elbow=rig.space.InverseTransformPoint(rig.bones[16].position);
            Vector2 wrist=rig.space.InverseTransformPoint(rig.bones[17].position);
            Vector2 target=rig.space.InverseTransformPoint(f.GrappleAnchor);
            Vector2 toward=target-shoulder;
            if(toward.sqrMagnitude>.0001f){
                Vector2 dir=toward.normalized;
                float length=Vector2.Distance(shoulder,elbow)+Vector2.Distance(elbow,wrist);
                float load=E(.02f,.059f,age)*(1f-E(.063f,.153f,age));
                float reach=Mathf.Min(toward.magnitude,length*(.94f-.105f*load));
                var side=new Vector2(-dir.y,dir.x);
                // Make space beside the head on overhead catches.
                Vector2 goal=shoulder+dir*reach+Vector2.left*(.36f*E(.38f,.90f,dir.y));
                var pole=shoulder+dir*.28f+side*.62f;
                rig.PlaceWallContact(2,rig.space.TransformPoint(goal),Palm,Vector2.SignedAngle(Vector2.down,dir),pole,Reach);
            }
            Grip=rig.bones[17].TransformPoint(Palm);
        }
    }
}
