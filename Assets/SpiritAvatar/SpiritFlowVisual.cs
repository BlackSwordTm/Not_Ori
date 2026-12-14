// FlowLab experiment. The saved PlatformLab and ProceduralLab keep their original drivers.

using UnityEngine;
namespace ForestSpiritFresh
{
    [DisallowMultipleComponent]
    public sealed class SpiritFlowVisual : MonoBehaviour
    {
        public SpiritRig2D rig;
        public SpiritMotionFrame motor;
        public bool manual;
        public string Motion{get;private set;}="Idle";
        public float RunPhase=>phase;
        public int VisualTransitions{get;private set;}
        sealed class Pose
        {
            public float[] z;
            public Vector3[] joints;
            public Vector3 root;
            public int view;
        }
        Pose[] poses;
        readonly SpiritActionAnimation actions=new SpiritActionAnimation();
        public string ActionMotion=>actions.Name;
        public float ActionHands=>actions.Hands;
        public float GlideLift=>actions.GlideLift;
        public float CorpseOpacity=>actions.CorpseOpacity;
        Pose wallTakeoff, grappleTakeoff;
        readonly SpiritGrappleAnimation grapple=new SpiritGrappleAnimation();
        public float GrappleReach=>grapple.Reach;
        public float GrappleReveal=>Motion.StartsWith("Grapple",System.StringComparison.Ordinal)?grapple.Reveal:0f;
        public Vector2 GrappleGrip=>grapple.Grip;
        readonly SpiritWallAnimation wallAnimation=new SpiritWallAnimation();
        public float WallContactWeight=>wallAnimation.Contact;
        public float ClimbPhase=>wallAnimation.Phase;
        public float NearGripError=>wallAnimation.NearGripError;
        public float FarGripError=>wallAnimation.FarGripError;
        readonly SpiritArmLayer arms=new SpiritArmLayer();
        bool demoNear,demoFar;
        public void SetArmAction(SpiritArmSide side,Vector3 shoulderElbowWrist,float weight=1f)=>arms.Set(side,shoulderElbowWrist,weight);
        public void ClearArmAction(SpiritArmSide side)=>arms.Clear(side);
        public float ArmActionWeight(SpiritArmSide side)=>arms.Weight(side);
        Pose requested,now,cyclePose,candidate,nextStep,contactPose;
        float[] angularRate;
        Vector3[] jointRate;Vector3 rootRate;
        int lastDirection;
        float phase,readyIdle,landingStrength,dashAge,landingAge=1,fallSpeed,landedX,moveWeight,drive,lastSpeed;
        float airAge,airVelocity,profileFloor,terrainLift,landingStartY;
        int seenJumps,lastRespawns,landingLeg=-1;
        bool launched,groundBefore,airborne,runningLanding;
        int planted=-1;
        float plantX;
        public float RawContactError{get;private set;}
        public float CorrectedContactError{get;private set;}
        public float ContactWeight{get;private set;}
        Pose[] run;
        SpiritProfileShape volume;
        SpiritTurnHead turnHead;
        Renderer[] lookRenderers;
        bool[] idleRenderer;
        MaterialPropertyBlock lookBlock;
        float look,lastPaint=-1;
        public float ProfileAmount=>look; public float RunLift {get;private set;}
        static readonly int LookThreshold=Shader.PropertyToID("_LookThreshold");
        static readonly int LookLayer=Shader.PropertyToID("_LookLayer");
        public float RunFrame=>phase*SpiritRunReference.Frames;
        void Start(){Prepare();}
        Pose N()=>new Pose{z=new float[rig.bones.Length],joints=new Vector3[rig.bones.Length]};
        void Copy(Pose a,Pose b)
        {
            System.Array.Copy(a.z,b.z,a.z.Length);
            System.Array.Copy(a.joints,b.joints,a.joints.Length);
            b.root=a.root;b.view=a.view;
        }
        Pose Grab()
        {
            var f=N(); f.view=rig.CurrentView; f.root=rig.space.localPosition;
            for(int j=0;j<f.z.Length;j++){f.z[j]=rig.bones[j].localEulerAngles.z;f.joints[j]=rig.bones[j].localPosition;}
            return f;
        }
        public void Prepare()
        {
            if(poses!=null)return;
            rig.liveIK=false;
            poses=new Pose[17];
            for(int i=0;i<11;i++){if(i<6)rig.SetSample(i);else rig.SetJumpArtwork(i);poses[i]=Grab();}
            rig.SetJumpArtwork(15);poses[15]=Grab();
            rig.SetJumpArtwork(16);poses[16]=Grab();
            // The near hand leads the lift. The far elbow stays low, and both
            // forearms lower into contact instead of flicking behind at the apex.
            AirArms(6, 18,-37, 22,-23);
            AirArms(16,-26,-93, 10,-47);
            AirArms(7, -32,-98,  8,-52);
            AirArms(8, -20,-74, 12,-41);
            AirArms(9, -10,-46, 16,-29);
            AirArms(15, -5,-31, 12,-22);
            AirArms(10,-16,-57, 14,-34);
            run=new Pose[SpiritRunReference.Frames];
            for(int i=0;i<run.Length;i++){rig.SetReferenceRun(i);run[i]=Grab();}
            rig.SetSample(-1);poses[11]=Grab();profileFloor=rig.ReferenceFloorOffset();
            rig.SetDashPose(false);poses[13]=Grab();
            rig.SetDashPose(true);poses[14]=Grab();
            rig.SetSample(-2);poses[12]=Grab();
            now=Grab();requested=N();cyclePose=N();candidate=N();nextStep=N();contactPose=N();
            angularRate=new float[rig.bones.Length];jointRate=new Vector3[rig.bones.Length];lastDirection=1;rig.FaceRight(true);
        }
        void AirArms(int key,float upper,float fore,float otherUpper,float otherFore)
        {
            var p=poses[key];
            void Set(int shoulder,float lift,float bend,float wrist){
                float a=lift-Vector2.SignedAngle(Vector2.down,(Vector2)(rig.ProfileRest(shoulder+1)-rig.ProfileRest(shoulder)));
                float b=bend-Vector2.SignedAngle(Vector2.down,(Vector2)(rig.ProfileRest(shoulder+2)-rig.ProfileRest(shoulder+1)));
                p.z[shoulder]=a-p.z[0]-p.z[1];
                p.z[shoulder+1]=b-a;
                p.z[shoulder+2]=wrist;
            }
            Set(15,upper,fore,4f);
            Set(18,otherUpper,otherFore,2f);
        }
        void Blend(Pose a,Pose b,float t,Pose o)
        {
            o.view=b.view;
            for(int i=0;i<a.z.Length;i++)
            {
                o.joints[i]=Vector3.LerpUnclamped(a.joints[i],b.joints[i],t);
                o.z[i]=Mathf.LerpAngle(a.z[i],b.z[i],t);
            }
            o.root=Vector3.LerpUnclamped(a.root,b.root,t);
        }
        static float Ease(float a,float b,float x)=>Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,x));
        void RenderPose(Pose p,bool idle)
        {
            for(int i=0;i<p.z.Length;i++)
            {
                rig.bones[i].localPosition=p.joints[i];
                if(rig.SetAnimatedEarBase(i,p.z[i]))continue;
                rig.bones[i].localRotation=Quaternion.Euler(0,0,p.z[i]);
            }
            var v=p.root;
            if(idle)v.y+=Mathf.Sin(Time.time*2.7f)*.012f;
            rig.space.localPosition=v;
        }
        void DrawLook(float amount)
        {
            bool profile=amount>.0001f,idle=amount<.9999f;
            if(rig.skins[0].activeSelf!=profile)rig.skins[0].SetActive(profile);
            if(rig.skins[1].activeSelf!=idle)rig.skins[1].SetActive(idle);
            if(turnHead==null)turnHead=new SpiritTurnHead(rig);
            turnHead.Set(Ease(0,1,amount));
            if(profile&&volume==null)volume=new SpiritProfileShape(rig,false,true);
            if(volume!=null){
                volume.OpenHands=Mathf.Max(wallAnimation.Contact,actions.OpenHands);
                volume.Set(rig,profile);
            }
            if(volume==null||Mathf.Approximately(amount,lastPaint))return;
            lastPaint=amount;
            if(lookRenderers==null||lookBlock==null){
                lookRenderers=rig.GetComponentsInChildren<Renderer>(true);
                idleRenderer=new bool[lookRenderers.Length];
                for(int i=0;i<lookRenderers.Length;i++)
                    idleRenderer[i]=lookRenderers[i].transform.IsChildOf(rig.skins[1].transform);
                lookBlock=new MaterialPropertyBlock();
            }
            float threshold=Ease(.26f,.75f,amount);
            for(int i=0;i<lookRenderers.Length;i++){
                var r=lookRenderers[i];if(!r||turnHead.Owns(r))continue;
                r.GetPropertyBlock(lookBlock);
                lookBlock.SetFloat(LookThreshold,threshold);
                lookBlock.SetFloat(LookLayer,profile&&idle?(idleRenderer[i]?-1:1):0);
                r.SetPropertyBlock(lookBlock);
            }
        }
        public float LandingCompression { get; private set; }
        public float LandingSink { get; private set; }
        public float LandingSupportYError { get; private set; }
        public bool CarryingStep { get; private set; }
        public float DriveLean { get; private set; }
        public void StepVisual(float dt)
        {
            Prepare();dt=Mathf.Max(.001f,dt);
            var v=motor.Velocity;
            float speed=Mathf.Abs(v.x);
            bool grounded=motor.Grounded;
            bool moving=speed>.20f||Mathf.Abs(motor.Axis)>.05f;
            int face=(motor.Dashing||speed<.40f)?motor.Facing:(v.x>0?1:-1);
            bool wallPush=wallAnimation.Advance(motor,dt);
            if(wallPush){
                wallTakeoff=Grab();
                wallTakeoff.view=0;
                Copy(wallTakeoff,now);
                ArrayClear();
                rig.NudgeEars(64f);
            }
            if(motor.OnWall)face=motor.WallSide;
            else if(wallAnimation.Pushing)face=wallAnimation.FaceWallDuringPush?wallAnimation.PushSide:-wallAnimation.PushSide;
            bool grappleRelease=grapple.Step(motor,face,dt);
            if(grappleRelease&&!grounded&&!motor.Dashing&&!motor.OnWall){
                grappleTakeoff=Grab();
                grappleTakeoff.view=0;
                Copy(grappleTakeoff,now);
                ArrayClear();
                rig.NudgeEars(41f);
            }
            if(grapple.Holding||grapple.Releasing&&!grounded&&!motor.Dashing&&!motor.OnWall&&grapple.Release<.42f)
                face=grapple.Facing;
            actions.Step(motor,dt);
            bool bashAim=actions.BashAim(motor);
            if((bashAim||actions.BashLaunch)&&Mathf.Abs(motor.BashDirection.x)>.19f)
                face=motor.BashDirection.x>0?1:-1;
            if(actions.SwingFacing&&!motor.Dashing&&!motor.Grappling&&!motor.OnWall&&!bashAim)face=motor.AttackFacing;
            if(actions.Death)face=lastDirection;
            bool reversing=grounded&&Mathf.Abs(motor.Axis)>.05f&&face!=motor.Facing;
            if(motor.Respawns!=lastRespawns){
                lastRespawns=motor.Respawns;
                Copy(poses[12],now);ArrayClear();arms.Reset();demoNear=demoFar=false;
                groundBefore=false;landingAge=1;airAge=airVelocity=fallSpeed=moveWeight=drive=0;
                phase=0;readyIdle=terrainLift=0;planted=-1;look=0;airborne=runningLanding=false;
                grappleTakeoff=null;
            }
            if(face!=lastDirection){
                lastDirection=face;
                rig.FaceRight(face>0);planted=-1;landingLeg=-1;
                rig.NudgeEars(33f);
            }
            if(motor.JumpCount!=seenJumps){
                seenJumps=motor.JumpCount;airAge=0;airVelocity=v.y;launched=true;
                fallSpeed=0;planted=-1;
            }
            bool touched=grounded&&!groundBefore&&airborne&&fallSpeed>1.2f;
            if(touched){
                landingStrength=Ease(1.2f,15f,fallSpeed);
                landingAge=0;
                runningLanding=speed>1.55f&&Mathf.Abs(motor.Axis)>.05f;
                landingStartY=rig.space.localPosition.y;
                Copy(now,contactPose);
                landingLeg=rig.ContactPoint(0).y<=rig.ContactPoint(1).y?0:1;
                landedX=rig.ContactPoint(landingLeg).x;
                phase=(landingLeg*6+1.62f)/run.Length;
                planted=-1;rig.NudgeEars(Mathf.Lerp(24f,82f,landingStrength));
            }
            if(!grounded){
                if(groundBefore){airAge=0;airVelocity=v.y;fallSpeed=0;}
                airAge+=dt;
                fallSpeed=Mathf.Max(fallSpeed,-v.y);
                airVelocity=Mathf.MoveTowards(airVelocity,v.y,73f*dt);
                landingAge=1;airborne=true;
            }else{
                landingAge+=dt;airAge=0;launched=false;airborne=false;
            }
            groundBefore=grounded;
            float rawDrive=grounded?Mathf.Clamp((speed-lastSpeed)/Mathf.Max(dt,.012f)/43f,-1,1):0;
            if(reversing)rawDrive=Mathf.Min(-.60f,rawDrive);
            drive=Mathf.Lerp(drive,rawDrive,1-Mathf.Exp(-16*dt));lastSpeed=speed;
            DriveLean=drive;
            float pace=Mathf.Clamp01(speed/motor.maxRun);
            float gait=Ease(.25f,motor.maxRun*.87f,speed);
            if(grounded&&!motor.Dashing){
                if(Motion=="Idle"&&moving&&!touched)phase=1.79f/run.Length;
                // Travel controls stride phase; a stationary body cannot keep cycling its feet.
                float coast=!runningLanding&&(touched||landingAge<.148f)?Mathf.Lerp(.23f,1,Ease(.048f,.126f,landingAge)):1;
                phase=Mathf.Repeat(phase+(speed/4.06f)*dt*coast,1f);
            }
            moveWeight=Mathf.MoveTowards(moveWeight,grounded?gait:gait*.90f,dt*(gait>moveWeight?7.2f:5.8f));
            readyIdle=grounded&&!moving&&!motor.Dashing?readyIdle+dt:0f;
            dashAge=motor.Dashing?dashAge+dt:0f;
            float settle=runningLanding?Mathf.Lerp(.205f,.305f,landingStrength):Mathf.Lerp(.119f,.242f,landingStrength);
            string state;
            LandingCompression=LandingSink=LandingSupportYError=RunLift=0;CarryingStep=false;
            if(bashAim||actions.Death){
                state=bashAim?"BashAim":"Death";
                Copy(poses[11],requested);
            }else if(motor.Dashing){
                state="Dash";Blend(poses[13],poses[14],Ease(.012f,.114f,dashAge),requested);
                if(!grounded)requested.root.y-=.14f;
            }else if(grapple.Holding){
                state=grapple.Catching?"GrappleCatch":motor.GrapplePull?"GrapplePull":"GrappleSwing";
                Copy(poses[11],requested);
                grapple.Body(requested.z,ref requested.root,motor.GrapplePull);
            }else if(motor.OnWall){
                state=motor.Climbing?"Climb":"WallSlide";
                Copy(poses[11],requested);
                wallAnimation.Body(requested.z,ref requested.root,motor.Climbing);
            }else if(wallTakeoff!=null&&wallAnimation.Pushing&&!grounded){
                state="WallJump";
                Blend(wallTakeoff,poses[7],Ease(.035f,.225f,wallAnimation.PushAge),requested);
                wallAnimation.Push(requested.z,ref requested.root);
            }else if(!grounded){
                state="Air";
                if(launched&&airAge<.128f){
                    if(airAge<.03f)Blend(poses[16],poses[6],.36f*(1-Ease(.014f,.030f,airAge)),requested);
                    else Blend(poses[16],poses[7],Ease(.045f,.128f,airAge),requested);
                }else if(!launched&&airVelocity<=0){
                    Blend(poses[11],poses[9],Ease(.012f,.224f,airAge),requested);
                    float reach=Ease(3.2f,9.3f,-airVelocity);
                    for(int i=9;i<=14;i++) requested.z[i]=Mathf.LerpAngle(requested.z[i],poses[15].z[i],.86f*reach);
                    requested.root.y=Mathf.Lerp(requested.root.y,-.034f,reach);
                }else if(airVelocity>=0)
                    Blend(poses[7],poses[8],1-Ease(.5f,motor.jumpSpeed*.79f,airVelocity),requested);
                else{
                    Blend(poses[8],poses[9],Ease(.24f,10f,-airVelocity),requested);
                    float reach=Ease(6f,15.5f,-airVelocity);
                    for(int i=9;i<=14;i++)requested.z[i]=Mathf.LerpAngle(requested.z[i],poses[15].z[i],.8f*reach);
                    requested.root.y=Mathf.Lerp(requested.root.y,-.055f,reach);
                }
                // Speed changes the body attitude, not the shape or timing of the hand arc.
                requested.z[0]+=6.2f*pace;requested.z[1]+=3.8f*pace;
                requested.z[2]-=4.2f*pace;
                if(grappleTakeoff!=null&&grapple.Releasing){
                    state="GrappleRelease";
                    Blend(grappleTakeoff,requested,grapple.Release,candidate);
                    Copy(candidate,requested);
                }
            }else if(landingAge<settle){
                state="Land";
                float bottom=runningLanding?Mathf.Lerp(.080f,.114f,landingStrength):Mathf.Lerp(.035f,.060f,landingStrength);
                float t=Ease(0,bottom,landingAge);
                float depth=Mathf.Lerp(.27f,.92f,landingStrength);
                Blend(runningLanding?contactPose:poses[15],poses[10],t*depth,candidate);
                GroundPose(speed,pace,nextStep);
                float inherit=moving?Ease(bottom*(runningLanding?.94f:.82f),settle,landingAge):Ease(bottom+.022f*landingStrength,settle,landingAge);
                Blend(candidate,nextStep,inherit,requested);
                if(moving&&landingLeg>=0){
                    // Impact bends the body over the same ongoing running cycle.
                    // Give the free leg its next stride immediately; only redirect the just-landed foot briefly.
                    float load=t*(1-inherit)*Ease(.25f,.82f,pace);
                    requested.z[1]=Mathf.LerpAngle(requested.z[1],nextStep.z[1],.72f*load);
                    int swing=landingLeg==0?12:9;
                    float strideBlend=runningLanding?Ease(0f,.064f,landingAge):.48f*load;
                    requested.z[swing]=Mathf.LerpAngle(requested.z[swing],nextStep.z[swing],strideBlend);
                    requested.z[swing+1]=Mathf.LerpAngle(requested.z[swing+1],nextStep.z[swing+1],strideBlend);
                    requested.z[swing+2]=Mathf.LerpAngle(requested.z[swing+2],nextStep.z[swing+2],strideBlend);
                    if(runningLanding){
                        float transfer=Ease(.052f,.130f,landingAge);
                        int leg=landingLeg==0?9:12;
                        for(int j=0;j<3;j++)requested.z[leg+j]=Mathf.LerpAngle(requested.z[leg+j],nextStep.z[leg+j],transfer);
                    }
                }
                LandingCompression=depth*t*(1-inherit);
                CarryingStep=moving&&inherit>.08f;
                // Chest absorbs the impact; the gaze follows with a smaller, delayed tilt.
                requested.z[1]+=17f*LandingCompression;
                requested.z[2]-=5.0f*LandingCompression;
            }else if(moving||readyIdle<.132f){
                state=(reversing||drive<-.25f||Mathf.Abs(motor.Axis)<.05f)?"Brake":"Run";
                GroundPose(speed,pace,requested);
            }else{
                state="Idle";Copy(poses[12],requested);
            }
            if(state!=Motion){
                Motion=state;VisualTransitions++;
                if(state=="Dash")rig.NudgeEars(-110f);
                if(state=="Air")planted=-1;
            }
            if(requested.view==1&&actions.NeedsBind(motor))
                Copy(poses[11],requested);
            arms.Apply(requested.z,dt,state!="Dash");
            actions.Apply(rig,motor,lastDirection,dt,requested.z,ref requested.root,ref requested.view);
            FollowPose(state,dt);
            float viewTime=actions.Name=="Attack"?.059f:state=="Dash"?.069f:state=="Air"?.115f:requested.view==0?.140f:.123f;
            look=Mathf.MoveTowards(look,requested.view==0?1:0,dt/viewTime);
            RenderPose(now,state=="Idle");
            if(motor.OnWall&&!actions.Death)wallAnimation.Place(rig,motor);
            if(grapple.Holding&&!actions.Death)grapple.Place(rig,motor);
            ContactWeight=RawContactError=CorrectedContactError=0;
            if(motor.WorldUp&&grounded&&!grapple.Holding&&!bashAim&&!actions.Death&&state!="Idle"&&state!="Dash"){
                float idx=phase*run.Length;
                var offset=rig.space.localPosition;
                var floor=rig.transform.position;
                var surface=Physics2D.Raycast(floor+Vector3.up*.27f,Vector2.down,.52f,motor.terrain);
                float correction=surface.collider&&surface.distance>.013f?Mathf.Clamp((surface.point.y-floor.y)/Mathf.Max(.1f,rig.space.lossyScale.y),-.23f,.16f):0f;
                float fly=Flight(idx)*.74f*moveWeight*(state=="Land"?Ease(.06f,.18f,landingAge):1);
                terrainLift=Mathf.Lerp(terrainLift,correction,1f-Mathf.Exp(-21f*dt));
                float naturalFloor=rig.ReferenceFloorOffset()+fly+correction;
                float steadyFloor=profileFloor-.125f+terrainLift;
                // Two flight crests per run loop, aligned to the reference's frames 5/11.
                // This is drawn locomotion, not a hop applied to the gameplay body.
                if(state!="Land"){
                    float bounce=RunBounce(idx)*Ease(.16f,.81f,moveWeight);
                    steadyFloor+=bounce;
                    RunLift=bounce*rig.space.lossyScale.y;
                }
                float steady=Ease(.25f,.82f,moveWeight)*(state=="Land"?Ease(.078f,.192f,landingAge):1f);
                float floorY=Mathf.Lerp(naturalFloor,steadyFloor,steady);
                if(state=="Land"&&runningLanding)
                    floorY=Mathf.Lerp(landingStartY,steadyFloor,Ease(0f,.135f,landingAge));
                float f=Ease(.26f,.96f,look);
                offset.y=Mathf.Lerp(offset.y,floorY,f);
                rig.space.localPosition=offset;
                if(state=="Land"&&landingLeg>=0&&look>.91f){
                    // Take sole targets from the pose before dropping the pelvis.
                    // Lock the load-bearing ankle vertically with the same fixed-length rig.
                    Vector2 near=rig.ContactPoint(0),far=rig.ContactPoint(1);
                    float scale=rig.space.lossyScale.y;
                    float drop=LandingCompression*Mathf.Lerp(.118f,runningLanding?.484f:.395f,landingStrength);
                    LandingSink=drop*scale;
                    offset.y-=drop;
                    rig.space.localPosition=offset;
                    int support=near.y<=far.y?0:1;
                    if(moving&&Mathf.Abs(near.y-far.y)<.105f) support=landingLeg;
                    float supportY=support==0?near.y:far.y;
                    if(runningLanding){
                        float soleOffset=rig.SoleY(support)-rig.ContactPoint(support).y;
                        supportY=floor.y+correction*scale-.008f-soleOffset;
                        // If contact extends the leg, let the pelvis yield rather than hovering above the sole.
                        int h=support==0?9:12;
                        Vector2 hip=rig.bones[h].position,knee=rig.bones[h+1].position,ankle=rig.bones[h+2].position;
                        float length=Vector2.Distance(hip,knee)+Vector2.Distance(knee,ankle)-.004f;
                        float dx=ankle.x-hip.x;
                        float maxDown=Mathf.Sqrt(Mathf.Max(.001f,length*length-dx*dx));
                        float ankleGoal=ankle.y+supportY-rig.ContactPoint(support).y;
                        float yieldToGround=Mathf.Clamp(hip.y-ankleGoal-maxDown,0f,.115f);
                        offset.y-=yieldToGround/scale;
                        rig.space.localPosition=offset;
                    }
                    for(int i=0;i<2;i++){
                        float priorY=i==0?near.y:far.y;
                        float goalY=i==support?supportY:Mathf.Max(priorY-LandingSink,supportY+.007f);
                        float lift=goalY-rig.ContactPoint(i).y;
                        if(lift>.0001f||(runningLanding&&i==support&&lift<-.0001f))rig.CorrectContact(i,new Vector2(0f,lift),runningLanding?-1:0);
                    }
                    LandingSupportYError=Mathf.Abs(rig.ContactPoint(support).y-supportY);
                }
                if(state=="Land"&&landingLeg>=0&&moving&&look>.91f){
                    HoldContact(landingLeg,landedX,Ease(.006f,.034f,landingAge)*(1-Ease(runningLanding?.055f:.086f,runningLanding?.109f:.154f,landingAge)));
                    planted=landingLeg;plantX=landedX;
                }else if(state=="Land"&&moveWeight>.36f&&look>.91f&&!reversing){
                    UpdateRunContact(idx,reversing);
                }else if(state=="Land"||look<=.91f||reversing)planted=-1;
                if(state!="Land"&&look>.91f&&!reversing){
                    RunFootPlacement(idx,steady,floor.y+terrainLift*rig.space.lossyScale.y-.008f);
                }
                if(state=="Land"&&steady>.001f&&look>.91f){
                    // The legs adapt to the floor, not the height of the trunk to each changing sole.
                    float plane=floor.y+terrainLift*rig.space.lossyScale.y-.008f;
                    float step=Mathf.Repeat(idx,6f);
                    int stance=idx<6f?0:1;
                    float load=Ease(.92f,1.81f,step)*(1-Ease(3.55f,4.78f,step));
                    for(int i=0;i<2;i++){
                        float dy=plane-rig.SoleY(i);
                        float weight=dy>0f?1f:(i==stance?load:0f);
                        if(state=="Land"&&dy<0f) weight=0f;
                        if(weight>.0001f)rig.CorrectContact(i,new Vector2(0f,Mathf.Clamp(dy,-.24f,.32f)*weight*steady),state=="Land"&&!runningLanding?0:-1);
                    }
                }
            }else planted=-1;
            float visibleLook=look;
            if(state=="WallJump"){
                float turn=Ease(.020f,.078f,wallAnimation.PushAge)*(1f-Ease(.078f,.16f,wallAnimation.PushAge));
                visibleLook=Mathf.Min(look,1f-.62f*turn);
            }
            DrawLook(visibleLook);
        }
        void GroundPose(float speed,float pace,Pose output){
            SampleRun(phase*run.Length,cyclePose);
            Blend(poses[11],cyclePose,Ease(0f,.88f,moveWeight),output);
            // Lean follows speed, never the step phase. Keep the existing
            // limb swing in world orientation when replacing the trunk curves.
            float lean=Ease(.25f,.96f,pace);
            var neutral=poses[11];
            float hips=neutral.z[0]+20f*lean;
            // Small follow-through in the chest only, tied to the same smooth waveform.
            float chest=neutral.z[1]+12f*lean-14f*RunBounce(phase*run.Length)*lean;
            float hipDelta=Mathf.DeltaAngle(output.z[0],hips);
            float chestDelta=Mathf.DeltaAngle(output.z[1],chest);
            output.z[0]=hips;
            output.z[1]=chest;
            output.z[2]=neutral.z[2]-27f*lean+9f*RunBounce(phase*run.Length)*lean;
            output.z[9]-=hipDelta;output.z[12]-=hipDelta;
            output.z[15]-=hipDelta+chestDelta;output.z[18]-=hipDelta+chestDelta;
            float settle=Ease(.52f,1f,-drive)*(1-Ease(.45f,3.8f,speed));
            output.z[9]-=8*settle;output.z[10]+=15*settle;
            output.z[12]-=6*settle;output.z[13]+=13*settle;
        }
        void FollowPose(string state,float dt){
            now.view=requested.view;
            float stance=state=="Idle"?.070f:.054f;
            now.root=Vector3.SmoothDamp(now.root,requested.root,ref rootRate,stance,12f,dt);
            for(int i=0;i<now.z.Length;i++){
                float tau=actions.Name=="Attack"&&i>=15&&i<=20?.018f:
                    state=="Dash"?.031f:
                    i<=2?(i==2?state=="Air"?.066f:.085f:state=="Land"?.037f:.052f):
                    i>=9&&i<=14?(state=="Land"?.037f:state=="Air"?.051f:.035f):
                    i>=15&&i<=20?(state=="Air"?(i>=18?.083f:.065f):state=="Land"?.071f:.046f):.049f;
                now.z[i]=Mathf.SmoothDampAngle(now.z[i],requested.z[i],ref angularRate[i],tau,1760f,dt);
                now.joints[i]=Vector3.SmoothDamp(now.joints[i],requested.joints[i],ref jointRate[i],stance,8f,dt);
            }
        }
        void ArrayClear(){
            System.Array.Clear(jointRate,0,jointRate.Length);
            System.Array.Clear(angularRate,0,angularRate.Length);
            rootRate=Vector3.zero;
        }
        void HoldContact(int leg,float x,float weight){
            ContactWeight=weight;
            float dx=x-rig.ContactPoint(leg).x;
            RawContactError=Mathf.Abs(dx);
            rig.CorrectContact(leg,new Vector2(Mathf.Clamp(dx,-.29f,.29f)*weight,0f),Motion=="Land"&&!runningLanding?0:-1);
            CorrectedContactError=Mathf.Abs(x-rig.ContactPoint(leg).x);
        }

        float Flight(float key)
        {
            int k=Mathf.FloorToInt(key);
            return Mathf.Lerp(SpiritRunReference.Air(k%run.Length),SpiritRunReference.Air((k+1)%run.Length),Ease(0,1,key-k));
        }
        static readonly float[] RunElevation={.111f,.033f,-.044f,-.027f,.032f,.130f};
        static float RunBounce(float key){
            // Cubic interpolation with matched slopes across the mirrored half-strides.
            float half=Mathf.Repeat(key,6f);
            int i=Mathf.FloorToInt(half);float t=half-i;
            float a=RunElevation[(i+5)%6],b=RunElevation[i],c=RunElevation[(i+1)%6],d=RunElevation[(i+2)%6];
            float t2=t*t,t3=t2*t;
            return b+(c-b)*(3f*t2-2f*t3)+.5f*(c-a)*(t3-2f*t2+t)+.5f*(d-b)*(t3-t2);
        }
        void RunFootPlacement(float frame,float steady,float floorY){
            float step=Mathf.Repeat(frame,6f);
            int stance=frame<6f?0:1;
            float load=Ease(1.40f,2.13f,step)*(1f-Ease(3.35f,4.24f,step))*Ease(.36f,.81f,moveWeight);
            bool pin=load>.0001f;
            if(!pin)planted=-1;
            for(int i=0;i<2;i++){
                var foot=rig.ContactPoint(i);
                float horizontal=0f;
                bool support=i==stance&&pin;
                if(support){
                    if(planted!=i){plantX=foot.x;planted=i;}
                    RawContactError=Mathf.Abs(plantX-foot.x);
                    ContactWeight=load;
                    horizontal=Mathf.Clamp(plantX-foot.x,-.245f,.245f)*load;
                }
                float dy=floorY-rig.SoleY(i);
                // Do not chase the floor with the swing foot. Only trim small
                // penetrations; the authored swing and its knee arc are retained.
                float clearance=Mathf.Clamp(dy-.012f,0f,.043f);
                float vertical=support?Mathf.Lerp(clearance,Mathf.Clamp(dy,-.135f,.16f),load):clearance;
                var correction=new Vector2(horizontal,vertical*steady);
                if(correction.sqrMagnitude>1e-8f)
                    rig.CorrectContact(i,correction,-1,Mathf.Lerp(4f,19f,support?load:0f));
                if(support)CorrectedContactError=Mathf.Abs(plantX-rig.ContactPoint(i).x);
            }
        }
        void UpdateRunContact(float key,bool reversing)
        {
            // Ref: the legs trade support half a cycle apart.
            float step=Mathf.Repeat(key,6f);
            if(step<=1.68f||step>=4.12f||reversing){planted=-1;return;}
            int leg=key<6f?0:1;
            var point=rig.ContactPoint(leg);
            if(planted!=leg){plantX=point.x;planted=leg;}
            HoldContact(leg,plantX,Ease(1.68f,2.14f,step)*(1-Ease(3.43f,4.12f,step))*Ease(.36f,.81f,moveWeight));
        }
        void SampleRun(float key,Pose o)
        {
            int j=Mathf.FloorToInt(key);
            float t=key-j;
            var a=run[(j+run.Length-1)%run.Length];var b=run[j];var c=run[(j+1)%run.Length];var d=run[(j+2)%run.Length];
            Blend(b,c,t,o);
            for(int i=0;i<o.z.Length;i++){
               float step=Mathf.DeltaAngle(b.z[i],c.z[i]);
               float m0=.45f*Mathf.Clamp(Mathf.DeltaAngle(a.z[i],c.z[i]),-85,85);
               float m1=.45f*Mathf.Clamp(Mathf.DeltaAngle(b.z[i],d.z[i]),-85,85);
               o.z[i]=b.z[i]+step*(t*t*(3-2*t))+m0*t*(1-t)*(1-t)-m1*t*t*(1-t);
            }
        }
        public void PreviewReferenceRun(float key,bool right)
        {
            Prepare();SampleRun(Mathf.Repeat(key,run.Length),requested);
            rig.FaceRight(right);RenderPose(requested,false);
            var p=rig.space.localPosition;p.y=rig.ReferenceFloorOffset()+Flight(Mathf.Repeat(key,run.Length));rig.space.localPosition=p;
            DrawLook(1f);
        }
        public void PreviewProfileBind()
        {
            Prepare();
            var posed=poses[11];
            rig.FaceRight(false);RenderPose(posed,false);
            DrawLook(1f);
        }
        void OnDestroy(){volume?.Dispose();turnHead?.Dispose();}

    }
}
