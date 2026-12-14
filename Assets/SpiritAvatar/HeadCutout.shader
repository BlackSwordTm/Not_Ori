Shader "ForestSpiritFresh/HeadCutout" {
 Properties {
 [HideInInspector] _AvatarOpacity("Avatar opacity", Float)=1
 [HideInInspector] _AvatarFlash("Avatar flash", Color)=(0,0,0,0)
  _MainTex("Artwork",2D)="white"{}
  [HideInInspector] _LookThreshold("View threshold", Float)=0
  [HideInInspector] _LookLayer("View layer", Float)=0
  [HideInInspector] _MorphHead("Use paired UVs", Float)=0
  [HideInInspector] _HeadMix("Profile coverage", Float)=0
 }
 SubShader {
 Tags { "Queue"="AlphaTest+15" "RenderType"="TransparentCutout" }
 Cull Off ZWrite On Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "ViewTransition.cginc"
 sampler2D _MainTex;
 float _MorphHead,_HeadMix;
 struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
 struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
 v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.uv2=v.uv2;return o;}
 fixed4 frag(v2f i) : SV_Target {
   ForestSpiritLookClip(i.pos.xy);
   fixed4 p=tex2D(_MainTex,i.uv);
   if(_MorphHead>.5){
     fixed4 q=tex2D(_MainTex,i.uv2);
     fixed a=lerp(q.a,p.a,_HeadMix);
     clip(a-.07);
     return ForestSpiritFeedback(fixed4(lerp(q.rgb*q.a,p.rgb*p.a,_HeadMix)/max(a,.07),a), i.pos.xy);
   }
   clip(p.a-.07);return ForestSpiritFeedback(p,i.pos.xy);
 }
 ENDCG
 }
 }
}