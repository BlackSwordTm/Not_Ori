
Shader "ForestSpiritFresh/Artwork" {
Properties {
 [HideInInspector] _AvatarOpacity("Avatar opacity", Float)=1
 [HideInInspector] _AvatarFlash("Avatar flash", Color)=(0,0,0,0) [HideInInspector] _LookThreshold("View threshold", Float)=0
 [HideInInspector] _LookLayer("View layer", Float)=0

 _MainTex("Artwork",2D)="white"{} 
 _Raster("Raster",Float)=0
}
SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="Opaque" }
 Cull Off ZWrite On
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "ViewTransition.cginc"
 sampler2D _MainTex; float _Raster;
 struct appdata { float4 vertex : POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
 struct v2f { float4 pos : SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
 v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
  fixed4 frag(v2f i) : SV_Target {
   ForestSpiritLookClip(i.pos.xy);
   fixed4 a=tex2D(_MainTex,i.uv);
   fixed3 ink=i.color.rgb;
   #if !defined(UNITY_COLORSPACE_GAMMA)
   // Mesh colors were authored as sRGB values in the source Gamma project.
   ink=GammaToLinearSpace(ink);
   #endif
   return ForestSpiritFeedback(fixed4(lerp(ink,a.rgb,_Raster),1),i.pos.xy);
 }
 ENDCG
 }
}
}