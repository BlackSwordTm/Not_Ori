using System;
using UnityEngine;

// Small deterministic one-shots, modeled as a contact transient, body and texture.
internal static class SpiritSoundBank
{
    const int Rate=32000;
    const double Tau=2*Math.PI;
    static float Sin(double phase)=>(float)Math.Sin(phase);
    static float Exp(float x)=>Mathf.Exp(x);
    static float Gate(float t,float a,float b,float end)=>Mathf.Clamp01(t/a)*Mathf.Clamp01((end-t)/b);
    static float GlideTone(float t,float start,float end,float duration)
        =>Sin(Tau*(start*t+(end-start)*t*t/(2f*duration)));

    public static AudioClip Build(Sfx id)
    {
        float length=id switch {
            Sfx.FootNear=>.124f, Sfx.FootFar=>.139f, Sfx.FootBrake=>.205f,
            Sfx.Land=>.234f, Sfx.LandHeavy=>.331f,
            Sfx.Jump=>.185f, Sfx.DoubleJump=>.272f, Sfx.Dash=>.248f,
            Sfx.WallGrip=>.129f,Sfx.WallStep=>.158f,Sfx.WallJump=>.229f,
            Sfx.HookSwing=>.251f,Sfx.HookPull=>.282f,Sfx.HookRelease=>.139f,
            Sfx.GlideOpen=>.266f,Sfx.BashAim=>.236f,Sfx.BashLaunch=>.252f,
            Sfx.SpiritWind=>1.5f,Sfx.SpiritScrape=>1.35f,Sfx.RopeStrain=>1.2f,
            _=>0f
        };
        if(length<=0f)return null;
        int n=(int)(length*Rate);
        var data=new float[n];
        uint rng=(uint)(45153+187*(int)id);
        float lo=0f, mid=0f, hi=0f;
        for(int i=0;i<n;i++){
            float t=(float)i/Rate;
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
            float x=(rng&0x00ffffff)*(1f/8388608f)-1f;
            lo+=.045f*(x-lo);
            mid+=.27f*(x-mid);
            hi+=.72f*(x-hi);
            float grit=hi-mid, grain=(mid-lo)*1.7f, bottom=lo*2.7f;
            float leaf=grain*(.62f+.38f*Sin(Tau*(49f*t+17f*t*t)));
            float low=GlideTone(t,122f,58f,length);
            float slow=Exp(-13f*t), quick=Exp(-51f*t);
            float v=0f;
            switch(id){
                case Sfx.FootNear:
                case Sfx.FootFar:
                    float shift=id==Sfx.FootFar?.034f:.024f;
                    v=.31f*low*Exp(-34f*t)+.46f*leaf*Exp(-25f*t)+.19f*grit*quick;
                    if(t>shift)v+=(.38f*leaf+.065f*bottom)*Gate(t-shift,.004f,.026f,.083f)*Exp(-38f*(t-shift));
                    break;
                case Sfx.FootBrake:
                    v=.18f*low*quick+.62f*(.65f*leaf+.19f*grit)*Exp(-11f*t);
                    break;
                case Sfx.Land:
                case Sfx.LandHeavy:
                    bool heavy=id==Sfx.LandHeavy;
                    v=(heavy?.49f:.33f)*GlideTone(t,heavy?104f:147f,heavy?47f:79f,length)*Exp(-(heavy?17f:23f)*t);
                    v+=(.43f*bottom+.38f*leaf)*Exp(-25f*t)+.18f*grit*quick;
                    if(t>.033f)v+=.29f*leaf*Gate(t-.033f,.007f,.07f,.165f)*Exp(-17f*(t-.033f));
                    break;
                case Sfx.Jump:
                case Sfx.WallJump:
                    v=.26f*low*quick+.38f*grain*Exp(-14f*t)*Mathf.Min(1f,12f*t+0.38f);
                    if(id==Sfx.WallJump)v+=.20f*grit*quick+.19f*bottom*slow;
                    break;
                case Sfx.DoubleJump:
                    v=.35f*grain*Gate(t,.015f,.16f,length)+.17f*GlideTone(t,481f,862f,length)*Exp(-10f*t);
                    if(t>.043f)v+=.105f*GlideTone(t-.043f,741f,1312f,length)*Exp(-15f*(t-.043f))*Gate(t-.043f,.007f,.1f,.229f);
                    break;
                case Sfx.Dash:
                    v=(.29f*bottom+.54f*grain+.15f*grit)*Exp(-11f*t)*Mathf.Min(1f,.19f+30f*t)
                      +.19f*GlideTone(t,282f,78f,length)*Exp(-21f*t);
                    break;
                case Sfx.WallGrip:
                case Sfx.WallStep:
                    v=.23f*GlideTone(t,176f,84f,length)*Exp(-35f*t)+.66f*grain*Exp(-27f*t)+.11f*grit*quick;
                    if(t>.045f)v+=.26f*grit*Gate(t-.045f,.004f,.048f,.059f);
                    break;
                case Sfx.HookSwing:
                case Sfx.HookPull:
                    bool pull=id==Sfx.HookPull;
                    v=.24f*GlideTone(t,236f,103f,length)*quick+.43f*grit*Exp(-71f*t)
                      +.22f*Sin(Tau*(pull?708:573)*t)*Exp(-26f*t)+.14f*Sin(Tau*1441*t)*Exp(-54f*t);
                    if(t>.041f){
                        float a=t-.041f;
                        v+=.14f*GlideTone(a,pull?383f:525f,pull?960f:285f,length)*Exp(-12f*a)*Gate(a,.006f,.095f,length-.041f);
                    }
                    break;
                case Sfx.HookRelease:
                    v=.46f*leaf*Exp(-19f*t)+.18f*GlideTone(t,832f,306f,length)*Exp(-32f*t)+.09f*grit*quick;
                    break;
                case Sfx.GlideOpen:
                    v=(.43f*grain+.23f*bottom+.09f*grit)*Mathf.Sin(Mathf.PI*t/length)*Exp(-6f*t)
                      +.19f*leaf*Exp(-15f*t);
                    break;
                case Sfx.BashAim:
                    v=.095f*GlideTone(t,407f,635f,length)*Exp(-9f*t)+.096f*GlideTone(t,609f,955f,length)*Exp(-14f*t)+.22f*grain*slow;
                    break;
                case Sfx.BashLaunch:
                    v=.57f*grain*slow+.21f*bottom*Exp(-12f*t)+.18f*GlideTone(t,290f,90f,length)*Exp(-16f*t);
                    break;
                case Sfx.SpiritWind:
                    v=(.34f*bottom+.29f*grain+.052f*grit)*(.64f+.23f*Sin(Tau*2*t/length)+.09f*Sin(Tau*5*t/length));
                    break;
                case Sfx.SpiritScrape:
                    v=(.37f*grain+.14f*grit+.18f*bottom)*(.75f+.16f*Sin(Tau*11*t/length));
                    break;
                case Sfx.RopeStrain:
                    float wave=Sin(Tau*2*t/length);
                    v=(.19f*grain+.050f*Sin(Tau*179*t+3.1*wave)+.035f*Sin(Tau*321*t+2.7*wave))
                       *(.49f+.32f*wave);
                    break;
            }
            data[i]=v*(id>=Sfx.SpiritWind?1f:Gate(t,.003f,.019f,length));
        }
        // Blend the seam at the start; keep quiet texture, not an audible restart.
        if(id>=Sfx.SpiritWind){
            for(int i=0;i<384;i++)data[i]=Mathf.Lerp(data[n-384+i],data[i],i/383f);
            Array.Resize(ref data,n-384);
        }
        var clip=AudioClip.Create("iana_"+id.ToString().ToLowerInvariant(),data.Length,1,Rate,false);
        clip.SetData(data,0);
        return clip;
    }
}
