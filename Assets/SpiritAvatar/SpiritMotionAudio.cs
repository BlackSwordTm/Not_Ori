using UnityEngine;
using ForestSpiritFresh;

// Consumes only visual phase and snapshots of the controller. No input or physics changes.
internal sealed class SpiritMotionAudio : MonoBehaviour
{
    AudioSource air, scrape, rope;
    int reset=-1, jump, wallJump, doubleJump, attach, bash, hurt;
    bool grounded, run, climbing, onWall, dashing, gliding, aim, hooked;
    bool brakePlayed;
    float runPhase, climbPhase, drop, airTime, lastStep, lastSpeed, stillAge;
    public Sfx LastCue { get; private set; }
    public int Cues { get; private set; }

    internal void Sample(SpiritMotionFrame f,SpiritFlowVisual flow,SurfaceModifier ground,float dt,bool audible)
    {
        if(!audible||f.Dead || !AudioDirector.Instance){ Silence(); return; }
        if(reset!=f.Respawns){
            reset=f.Respawns; jump=f.JumpCount;wallJump=f.WallJumpCount;doubleJump=f.DoubleJumpCount;
            attach=f.GrappleAttachCount; bash=f.BashCount;hurt=f.HurtCount;grounded=f.Grounded;
            onWall=f.OnWall;dashing=f.Dashing;gliding=f.Gliding;aim=f.BashAiming;hooked=f.Grappling;
            run=climbing=brakePlayed=false;
            drop=airTime=stillAge=lastSpeed=0f;lastStep=1f;
        }
        lastStep+=dt;
        float speed=Mathf.Abs(f.Velocity.x), pace=Mathf.Clamp01(speed/f.maxRun);
        bool jumpNow=jump!=f.JumpCount, wallJumpNow=wallJump!=f.WallJumpCount, hurtNow=hurt!=f.HurtCount;
        bool justLanded=f.Grounded&&!grounded&&airTime>.054f&&drop>1.3f&&!jumpNow;
        if(!f.Grounded){
            airTime+=dt;
            // Keep the most recent descent, not an earlier fall before a grapple or glide.
            drop=Mathf.Max(-f.Velocity.y,drop-dt*42f);
        }else{
            if(justLanded){
                float impact=Mathf.InverseLerp(2f,15f,drop);
                Cue(impact>.61f?Sfx.LandHeavy:Sfx.Land,Mathf.Lerp(.30f,.84f,impact),.055f);
                lastStep=0f;
            }
            drop=airTime=0f;
        }

        if(wallJumpNow)Cue(Sfx.WallJump,.65f,.06f);
        else if(jumpNow)Cue(doubleJump!=f.DoubleJumpCount?Sfx.DoubleJump:Sfx.Jump,.56f,.08f);
        if(f.Dashing&&!dashing)Cue(Sfx.Dash,.66f,.075f);
        if(f.Gliding&&!gliding)Cue(Sfx.GlideOpen,.44f,.055f);
        if(f.OnWall&&!onWall&&!wallJumpNow)Cue(Sfx.WallGrip,.47f,.085f);
        if(f.Grappling&&(!hooked||attach!=f.GrappleAttachCount))Cue(f.GrapplePull?Sfx.HookPull:Sfx.HookSwing,.69f,.04f);
        if(hooked&&!f.Grappling&&!hurtNow&&!f.Dashing&&!f.BashAiming)Cue(Sfx.HookRelease,.42f,.055f);
        if(f.BashAiming&&!aim)Cue(Sfx.BashAim,.38f,.04f);
        if(bash!=f.BashCount)Cue(Sfx.BashLaunch,.56f,.055f);

        float phase=flow.RunFrame;
        bool strides=f.Grounded&&speed>.78f&&!f.Dashing&&!f.BashAiming&&!f.Grappling
            && (flow.Motion=="Run"||flow.Motion=="Brake"||flow.CarryingStep);
        if(!f.Grounded||speed<.4f||Mathf.Abs(f.Axis)>.18f&&f.Axis*f.Velocity.x>0f){stillAge=0;brakePlayed=false;}
        else stillAge+=dt;
        if(strides&&flow.Motion=="Brake"&&stillAge>.029f&&lastSpeed>speed&&speed>2.3f&&!brakePlayed&&lastStep>.038f){
            Cue(Sfx.FootBrake,Mathf.Lerp(.30f,.56f,pace),.07f);
            lastStep=0f;brakePlayed=true;
        }

        if(strides&&run&&!justLanded&&lastStep>.071f){
            float next=Mathf.Repeat(phase-runPhase,SpiritRunReference.Frames);
            // Load crests use the same phase as the visual foot placement, including mirrored strides.
            bool near=Passed(runPhase,next,2.13f,SpiritRunReference.Frames);
            bool far=Passed(runPhase,next,8.13f,SpiritRunReference.Frames);
            if(next<2.8f&&(near||far)){
                float trim=ground&&ground.Type!=SurfaceType.Normal?.80f:1f;
                Cue(near?Sfx.FootNear:Sfx.FootFar,trim*Mathf.Lerp(.31f,.57f,pace),.105f);
                lastStep=0f;
            }
        }
        float stroke=flow.ClimbPhase;
        if(f.Climbing&&climbing&&Mathf.Abs(f.Velocity.y)>.18f){
            float shift=f.Velocity.y>0f?Mathf.Repeat(stroke-climbPhase,1f):Mathf.Repeat(climbPhase-stroke,1f);
            float from=f.Velocity.y>0f?climbPhase:1f-climbPhase;
            if(shift<.40f&&(Passed(from,shift,.49f,1f)||Passed(from,shift,.99f,1f)))
                Cue(Sfx.WallStep,.37f,.115f);
        }

        float wind=f.Gliding?.16f+pace*.18f:0f;
        float wall=f.OnWall&&!f.Climbing?Mathf.InverseLerp(.2f,6f,-f.Velocity.y)*.27f:0f;
        float tension=f.Grappling&&!f.GrapplePull?Mathf.InverseLerp(.7f,9f,f.Velocity.magnitude)*.18f:0f;
        Loop(ref air,Sfx.SpiritWind,wind,.83f+.41f*pace,dt);
        Loop(ref scrape,Sfx.SpiritScrape,wall,.85f+wall,dt);
        Loop(ref rope,Sfx.RopeStrain,tension,.86f+.56f*tension,dt);

        grounded=f.Grounded;onWall=f.OnWall;climbing=f.Climbing;run=strides;dashing=f.Dashing;gliding=f.Gliding;
        aim=f.BashAiming;hooked=f.Grappling;jump=f.JumpCount;wallJump=f.WallJumpCount;doubleJump=f.DoubleJumpCount;
        attach=f.GrappleAttachCount;bash=f.BashCount;hurt=f.HurtCount;
        runPhase=phase;climbPhase=stroke;lastSpeed=speed;
    }

    static bool Passed(float previous,float advance,float marker,float period)
    {
        float gap=Mathf.Repeat(marker-previous,period);
        return advance>0f&&gap>0f&&gap<=advance;
    }

    void Cue(Sfx id,float level,float jitter)
    {
        LastCue=id;Cues++;
        float pitch=1f+jitter*Mathf.Sin(Cues*2.399963f+(int)id*.437f);
        AudioDirector.Instance.PlayMotionSfx(id,level,pitch);
    }

    void Loop(ref AudioSource source,Sfx id,float level,float pitch,float dt)
    {
        var director=AudioDirector.Instance;
        float goal=level*director.SfxVolume;
        if(!source){
            if(goal<.001f)return;
            var clip=director.GetSfxClip(id);
            if(!clip)return;
            source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;source.loop=true;source.spatialBlend=0f;
            source.volume=0f;source.clip=clip;
        }
        source.pitch=pitch;
        source.volume=Mathf.Lerp(source.volume,goal,1f-Mathf.Exp(-dt*(goal>source.volume?11f:17f)));
        if(goal>.001f&&!source.isPlaying)source.Play();
        if(goal<.001f&&source.volume<.001f&&source.isPlaying)source.Stop();
    }

    void Silence(){reset=-1;StopLoop(air);StopLoop(scrape);StopLoop(rope);}
    static void StopLoop(AudioSource source){if(source){source.Stop();source.volume=0f;}}
    void OnDisable()=>Silence();
}
