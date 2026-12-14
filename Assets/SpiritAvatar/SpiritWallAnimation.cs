using UnityEngine;

namespace ForestSpiritFresh
{
    internal sealed class SpiritWallAnimation
    {
        public float Contact { get; private set; }
        public float Phase => climbClock;
        public float PushAge { get; private set; } = 1f;
        public float NearGripError { get; private set; }
        public float FarGripError { get; private set; }
        public int PushSide { get; private set; }
        public bool Pushing => PushAge < .245f;
        public bool FaceWallDuringPush => PushAge < .078f;
        float climbClock, climbAmount, speed;
        int seenJumps, seenReset;

        static float E(float a,float b,float t) => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));

        public bool Advance(SpiritMotionFrame f,float dt)
        {
            if(f.Respawns!=seenReset){
                seenReset=f.Respawns;seenJumps=f.WallJumpCount;
                Contact=climbClock=climbAmount=speed=0f;PushAge=1f;
            }
            bool started=f.WallJumpCount!=seenJumps;
            if(started){
                seenJumps=f.WallJumpCount;PushSide=f.WallJumpSide;PushAge=0f;
            }else PushAge+=dt;
            if(f.Grounded||f.Dashing||f.OnWall&&!started)PushAge=1f;
            float grip=f.OnWall?1f:Pushing?1f-E(.0f,.16f,PushAge):0f;
            Contact=Mathf.MoveTowards(Contact,grip,dt*(grip>Contact?12f:9f));
            float climb=f.Climbing?E(.08f,2.1f,Mathf.Abs(f.Velocity.y)):0f;
            climbAmount=Mathf.Lerp(climbAmount,climb,1f-Mathf.Exp(-16f*dt));
            speed=Mathf.Lerp(speed,Mathf.Clamp(f.Velocity.y/6.5f,-1f,1f),1f-Mathf.Exp(-13f*dt));
            if(f.Climbing) climbClock=Mathf.Repeat(climbClock+f.Velocity.y*dt/.99f,1f);
            if(!f.OnWall&&!Pushing&&Contact<=0f) climbClock=0f;
            NearGripError=FarGripError=0f;
            return started;
        }

        public void Body(float[] z,ref Vector3 root,bool climbing)
        {
            float wave=climbing?Mathf.Sin(climbClock*2f*Mathf.PI)*climbAmount:0f;
            // Keep the hips off the wall while the chest closes the gap.
            root.x=.105f-.034f*climbAmount;
            root.y=-.12f+.052f*wave+(.047f*speed);
            z[0]=climbing?-11f+4f*wave:-14f;
            z[1]=climbing?20f+6f*wave:24f+3f*speed;
            z[2]=climbing?4f+5f*wave:12f;
            z[9]=42f; z[10]=-74f;z[11]=22f;
            z[12]=29f;z[13]=-57f;z[14]=18f;
            z[15]=-60f; z[16]=-60f; z[17]=-24f;
            z[18]=-52f; z[19]=-53f; z[20]=-26f;
        }

        public void Push(float[] z,ref Vector3 root)
        {
            float extend=E(.008f,.070f,PushAge)*(1f-E(.11f,.19f,PushAge));
            // One firm extension, then the ordinary airborne pose continues.
            root.x+=.12f*extend;
            z[0]-=13f*extend; z[1]-=10f*extend; z[2]+=9f*extend;
            z[10]+=24f*extend;z[13]+=29f*extend;
            z[16]+=13f*extend;z[19]+=11f*extend;
        }

        float Stroke(float offset)
        {
            float p=Mathf.Repeat(climbClock+offset,1f);
            // Lower relative to the rising body while planted; recover on the free stroke.
            return p<.48f ? Mathf.Lerp(.43f,-.43f,p/.48f) :
                Mathf.Lerp(-.43f,.43f,E(.48f,1f,p));
        }

        public void Place(SpiritRig2D rig,SpiritMotionFrame f)
        {
            if(!f.OnWall||!f.WallCollider||Contact<=0f)return;
            var sp=rig.space;
            // +X in bind art is behind the character, regardless of wall side.
            Vector2 away=((Vector2)sp.TransformVector(Vector3.right)).normalized;
            Vector2 chest=sp.TransformPoint(new Vector2(.04f,1.94f));
            Vector2 surface=f.WallCollider.ClosestPoint(chest);
            if(Vector2.Dot(chest-surface,away)<.005f)return;
            float x=Mathf.Clamp(sp.InverseTransformPoint(surface).x,-1.34f,-.32f);
            for(int i=0;i<4;i++){
                bool hand=i>=2, far=(i&1)!=0;
                float phase=far?.5f:0f;
                if(!hand)phase+=.5f;
                float cycle=f.Climbing?Stroke(phase)*climbAmount:0f;
                float swing=f.Climbing?E(.60f,.80f,Mathf.Repeat(climbClock+phase,1f))*
                    (1f-E(.86f,1f,Mathf.Repeat(climbClock+phase,1f)))*climbAmount:0f;
                float y=hand?(far?2.12f:2.48f):(far?.57f:.92f);
                y+=cycle+(hand?-.10f:.17f)*speed;
                Vector2 worldTarget=sp.TransformPoint(new Vector2(x,y));
                Vector2 actual=f.WallCollider.ClosestPoint(worldTarget+away*.19f);
                Vector2 delta=actual-worldTarget;
                // Don't chase the top/bottom corner out of reach from the wall's face.
                if(delta.sqrMagnitude>.26f*.26f)continue;
                worldTarget=actual+away*(.016f+(hand?.107f:.152f)*swing);
                float turn=hand?-146f:-16f;
                var tip=hand?new Vector2(0f,-.135f):new Vector2(-.18f,-.104f);
                var pole=hand?new Vector2(.50f,far?1.57f:1.75f):new Vector2(.31f,far?1.02f:1.22f);
                float error=rig.PlaceWallContact(i,worldTarget,tip,turn,pole,Contact);
                if(i==2) NearGripError=error;
                if(i==3) FarGripError=error;
            }
        }
    }
}
