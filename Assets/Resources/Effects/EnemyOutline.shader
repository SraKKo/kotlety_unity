Shader "RetyKotlety/EnemyOutline" {
 Properties {
  _OutlineColor ("Outline color",Color) = (1,.89,.65,1)
  _OutlinePixels ("Outline width in pixels",Range(1,6)) = 2
 }
 SubShader {
  Tags {"Queue"="Geometry+10" "RenderType"="Opaque" "IgnoreProjector"="True"}
  Pass {
   Cull Front
   ZTest LEqual
   ZWrite Off
   Blend Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float4 _OutlineColor;
   float _OutlinePixels;
   struct appdata {float4 vertex:POSITION;float3 normal:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct v2f {float4 position:SV_POSITION;UNITY_VERTEX_OUTPUT_STEREO};
   v2f vert(appdata input){
    v2f output;UNITY_SETUP_INSTANCE_ID(input);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.position=UnityObjectToClipPos(input.vertex);
    float3 viewNormal=mul((float3x3)UNITY_MATRIX_IT_MV,input.normal);
    float2 direction=viewNormal.xy*float2(UNITY_MATRIX_P[0][0],UNITY_MATRIX_P[1][1]);
    direction/=max(length(direction),.0001);
    output.position.xy+=direction*(_OutlinePixels*2/_ScreenParams.xy)*output.position.w;
    return output;
   }
   fixed4 frag(v2f input):SV_Target{return _OutlineColor;}
   ENDCG
  }
 }
 Fallback Off
}
