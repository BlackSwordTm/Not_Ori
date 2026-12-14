#ifndef FOREST_SPIRIT_VIEW_TRANSITION
#define FOREST_SPIRIT_VIEW_TRANSITION
float _LookThreshold, _LookLayer;
void ForestSpiritLookClip(float2 p)
{
    if(abs(_LookLayer)<.5) return;
    // One opaque surface per pixel, even where the views overlap.
    float2 xy=fmod(floor(p),4.0);
    float2 low=fmod(xy,2.0);
    float2 high=floor(xy*.5);
    float a=2.0*abs(low.x-low.y)+low.y;
    float b=2.0*abs(high.x-high.y)+high.y;
    float threshold=(4.0*a+b+.5)/16.0;
    clip(_LookLayer*(_LookThreshold-threshold));
}
float4 _AvatarFlash;
float _AvatarOpacity;
fixed4 ForestSpiritFeedback(fixed4 c, float2 p)
{
    float2 xy=fmod(floor(p),4.0);
    float2 low=fmod(xy,2.0);
    float2 high=floor(xy*.5);
    float a=2.0*abs(low.x-low.y)+low.y;
    float b=2.0*abs(high.x-high.y)+high.y;
    clip(_AvatarOpacity-(4.0*a+b+.5)/16.0);
    return fixed4(lerp(c.rgb,_AvatarFlash.rgb,saturate(_AvatarFlash.a)),c.a);
}
#endif