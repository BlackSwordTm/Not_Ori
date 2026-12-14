using UnityEngine;

namespace ForestSpiritFresh
{
    // One-shot gestures layered over the existing locomotion; none writes to the motor.
    internal sealed class SpiritActionAnimation
    {
        enum Move { None, DoubleJump, BashLaunch, Slash, Heal, Hurt, Death }
        Move move;
        int reset, jump, bash, slash, heal, hurt;
        bool deadBefore;
        float age, glide, aimTilt, slashVariant;
        public float Hands { get; private set; }
        public float OpenHands { get; private set; }
        public float CorpseOpacity => move==Move.Death ? Mathf.Lerp(1f,.15f,E(.22f,.77f,age)) : 1f;
        public float GlideLift=>E(0f,1f,glide);
        public bool SwingFacing=>move==Move.Slash&&age<.16f;
        public bool BashLaunch => move==Move.BashLaunch;
        public bool Death => move==Move.Death;
        public bool NeedsBind(SpiritMotionFrame f) => BashAim(f) || Death || move==Move.Hurt ||
            (!f.OnWall && !f.Grappling && !f.Dashing && (move==Move.Slash ||
            move==Move.Heal && Mathf.Abs(f.Velocity.x)<2f));
        public bool BashAim(SpiritMotionFrame f) => f.BashAiming && (move!=Move.Hurt && move!=Move.Death);
        public string Name { get; private set; } = "";

        static float E(float a,float b,float t) => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));
        static float Pulse(float a,float b,float c,float d,float t) => E(a,b,t)*(1f-E(c,d,t));

        public void Step(SpiritMotionFrame f,float dt)
        {
            if(f.Respawns!=reset){
                reset=f.Respawns; jump=f.DoubleJumpCount; bash=f.BashCount; slash=f.AttackCount;
                heal=f.HealCount; hurt=f.HurtCount; glide=aimTilt=0f; move=Move.None;
            }
            Move next=Move.None;
            if(f.Dead) { if(!deadBefore || move!=Move.Death) next=Move.Death; }
            else if(f.HurtCount!=hurt)next=Move.Hurt;
            else if(f.BashCount!=bash)next=Move.BashLaunch;
            else if(f.DoubleJumpCount!=jump)next=Move.DoubleJump;
            else if(f.AttackCount!=slash)next=Move.Slash;
            else if(f.HealCount!=heal)next=Move.Heal;
            if(next!=Move.None){
                move=next;age=0f;slashVariant=(f.AttackCount&1)==0?1f:0f;
            }else age+=dt;
            jump=f.DoubleJumpCount; bash=f.BashCount; slash=f.AttackCount;heal=f.HealCount;hurt=f.HurtCount;
            deadBefore=f.Dead;
            float limit=move==Move.DoubleJump?.34f:move==Move.BashLaunch?.34f:move==Move.Slash?.26f:
                move==Move.Heal?.51f:move==Move.Hurt?.33f:float.MaxValue;
            if(!f.Dead && (move==Move.Death || age>=limit))move=Move.None;
            if(f.OnWall||f.Grappling||f.Dashing)
            {
                if(move==Move.DoubleJump||move==Move.BashLaunch)move=Move.None;
            }
            float gliding=f.Gliding&&!f.Grounded&&!f.Dashing&&!f.Grappling&&!f.OnWall&&!f.BashAiming&&!f.Dead?1f:0f;
            glide=Mathf.MoveTowards(glide,gliding,dt*(gliding>glide?6.7f:8.5f));
            Hands=OpenHands=0f;
            Name="";
        }

        public void Apply(SpiritRig2D rig,SpiritMotionFrame f,int face,float dt,float[] z,ref Vector3 root,ref int view)
        {
            bool busy=f.OnWall||f.Grappling||f.Dashing;
            if(BashAim(f)){
                float aim=Mathf.Atan2(f.BashDirection.y,Mathf.Abs(f.BashDirection.x))*Mathf.Rad2Deg;
                aimTilt=Mathf.Lerp(aimTilt,aim,1f-Mathf.Exp(-16f*dt));
                Name="BashAim"; view=0; root=new Vector3(.02f,-.21f,root.z);
                z[0]=23f-aimTilt*.28f;z[1]=-9f+aimTilt*.13f;z[2]=aimTilt*.43f;
                Leg(rig,z,9,-52,42,19,1);Leg(rig,z,12,-26,32,14,1);
                Arm(rig,z,15,-42f-aimTilt*.47f,-96f-aimTilt*.66f,1f);
                Arm(rig,z,18,19f,-43f-aimTilt*.33f,1f);
                Hands=.86f;OpenHands=.65f;
            } else if(glide>.002f&&!busy){
                float g=E(0f,1f,glide);
                float forward=Mathf.Clamp(f.Velocity.x*face/8f,-1f,1f);
                if(f.Gliding){Name="Glide";view=0;}
                root.y=Mathf.Lerp(root.y,-.045f,g);
                z[0]=Mathf.LerpAngle(z[0],14f+9f*forward,g);
                z[1]=Mathf.LerpAngle(z[1],5f,g);
                z[2]=Mathf.LerpAngle(z[2],-13f-12f*forward,g);
                Leg(rig,z,9,26,44,28,g); Leg(rig,z,12,40,57,38,g);
                Arm(rig,z,15,51f,75f,g);
                Arm(rig,z,18,-71f,-96f,g);
                Hands=.82f*g;OpenHands=.59f*g;
            }

            if(move==Move.Death){
                Name="Death";view=0;
                float fall=E(.025f,.39f,age);
                float tuck=Pulse(0f,.105f,.17f,.36f,age);
                root.x+=.37f*fall;root.y-=.91f*fall;
                z[0]=Mathf.LerpAngle(z[0],-78f,fall)-11f*tuck;
                z[1]=Mathf.LerpAngle(z[1],-9f,fall)+33f*tuck;
                z[2]=Mathf.LerpAngle(z[2],-8f,fall)+18f*tuck;
                Leg(rig,z,9,-71,-25,-33,Mathf.Max(fall,tuck*.76f));
                Leg(rig,z,12,-52,-37,-16,Mathf.Max(fall,tuck*.69f));
                Arm(rig,z,15,-56f,-98f,Mathf.Max(fall,tuck));
                Arm(rig,z,18,31f,-37f,Mathf.Max(fall,tuck));
                Hands=.88f*fall;OpenHands=.74f*fall;
            }else if(move==Move.Hurt){
                Name="Hurt";view=0;
                float recoil=Pulse(0f,.052f,.085f,.299f,age);
                float backwards=Vector2.Dot(f.HurtDirection,f.Right)*face>=0f?-1f:1f;
                root.x+=.13f*backwards*recoil;root.y-=.18f*recoil;
                z[0]-=22f*backwards*recoil;z[1]-=28f*backwards*recoil;z[2]+=13f*backwards*recoil;
                Arm(rig,z,15,-45f,-115f,recoil);Arm(rig,z,18,42f,66f,recoil*.84f);
                if(!f.Grounded){Leg(rig,z,9,-34,39,22,recoil);Leg(rig,z,12,21,35,27,recoil);}
                Hands=.96f*recoil;OpenHands=.6f*recoil;
            }else if(move==Move.BashLaunch&&!busy&&!f.Grounded){
                Name="BashLaunch";view=0;
                float push=Pulse(-.021f,.043f,.112f,.31f,age);
                float tilt=Mathf.Clamp(Mathf.Atan2(f.BashDirection.y,Mathf.Abs(f.BashDirection.x))*Mathf.Rad2Deg,-80f,80f);
                z[0]=Mathf.LerpAngle(z[0],46f-tilt*.53f,push);
                z[1]=Mathf.LerpAngle(z[1],13f-tilt*.24f,push);
                z[2]=Mathf.LerpAngle(z[2],-33f+tilt*.65f,push);
                Leg(rig,z,9,43,54,46,push);Leg(rig,z,12,62,73,57,push);
                Arm(rig,z,15,-90f-tilt*.75f,-102f-tilt*.8f,push);
                Arm(rig,z,18,29f,61f,push);
                Hands=push;
            }else if(move==Move.DoubleJump&&!busy&&!f.Grounded&&!f.BashAiming){
                Name="DoubleJump";view=0;
                float tuck=Pulse(0f,.060f,.094f,.20f,age);
                float kick=Pulse(.064f,.144f,.186f,.32f,age);
                root.y-=.11f*tuck;
                z[0]+=12f*tuck;z[1]+=17f*tuck-9f*kick;z[2]-=12f*tuck;
                Leg(rig,z,9,-73,38,12,tuck);Leg(rig,z,12,-51,52,29,tuck);
                Leg(rig,z,9,15,25,11,kick);Leg(rig,z,12,38,51,31,kick*.85f);
                Arm(rig,z,15,-107,-156,Mathf.Max(tuck,.74f*kick));
                Arm(rig,z,18,-62,-107,tuck);
                Hands=.83f*Mathf.Max(tuck,kick);
            }else if(move==Move.Slash&&!busy&&!f.BashAiming){
                Name="Attack";view=0;
                float reach=Pulse(-.023f,.031f,.076f,.244f,age);
                float sweep=E(.015f,.103f,age);
                z[1]+=Mathf.Lerp(-8f,16f,sweep)*reach;z[2]-=12f*reach;
                Arm(rig,z,15,Mathf.Lerp(-89f-slashVariant*29f,-66f,sweep),
                    Mathf.Lerp(-107f-slashVariant*37f,-81f,sweep),reach);
                z[17]+=18f*reach;
                Arm(rig,z,18,16f,-41f,.59f*reach);
                Hands=Mathf.Max(Hands,reach);
            }else if(move==Move.Heal&&!busy&&!f.BashAiming){
                Name="Heal";view=0;
                float gather=Pulse(0f,.094f,.28f,.49f,age)*(f.Grounded&&Mathf.Abs(f.Velocity.x)<2f?1f:.68f);
                z[1]+=14f*gather;z[2]+=17f*gather;
                Arm(rig,z,15,-22f,-134f,gather); Arm(rig,z,18,-36f,-111f,gather);
                Hands=.92f*gather;OpenHands=.8f*gather;
            }
        }

        static void Leg(SpiritRig2D rig,float[] z,int thigh,float upper,float shin,float sole,float w)
        {
            var a=rig.ProfileRest(thigh);
            var b=rig.ProfileRest(thigh+1);
            var c=rig.ProfileRest(thigh+2);
            float first=upper-Vector2.SignedAngle(Vector2.down,b-a);
            float second=shin-Vector2.SignedAngle(Vector2.down,c-b);
            z[thigh]=Mathf.LerpAngle(z[thigh],first-z[0],w);
            z[thigh+1]=Mathf.LerpAngle(z[thigh+1],second-first,w);
            z[thigh+2]=Mathf.LerpAngle(z[thigh+2],sole-second,w);
        }

        static void Arm(SpiritRig2D rig,float[] z,int shoulder,float upper,float fore,float weight)
        {
            var a=rig.ProfileRest(shoulder);
            var b=rig.ProfileRest(shoulder+1);
            var c=rig.ProfileRest(shoulder+2);
            float first=upper-Vector2.SignedAngle(Vector2.down,b-a);
            float second=fore-Vector2.SignedAngle(Vector2.down,c-b);
            z[shoulder]=Mathf.LerpAngle(z[shoulder],first-z[0]-z[1],weight);
            z[shoulder+1]=Mathf.LerpAngle(z[shoulder+1],second-first,weight);
            z[shoulder+2]=Mathf.LerpAngle(z[shoulder+2],4f,weight);
        }
    }
}
