Shader "DodgeDislodge/GlueMilk" {
 Properties { _Tint("Milk",Color)=(.94,.97,.91,1) _Age("Age",Float)=0 _Alpha("Opacity",Float)=1 _Court("Live half bounds",Vector)=(10000,10000,0,0) }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"} Pass {
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 positionOS:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
 struct V {float4 positionCS:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
 CBUFFER_START(UnityPerMaterial) float4 _Tint;float _Age;float _Alpha;float4 _Court; CBUFFER_END
 V vert(A a){V o;o.positionCS=TransformObjectToHClip(a.positionOS.xyz);o.color=a.color;o.uv=a.uv;o.world=TransformObjectToWorld(a.positionOS.xyz);return o;}
 half4 frag(V i):SV_Target {clip(min(_Court.x-abs(i.world.x),_Court.y-abs(i.world.z)));float r=length(i.uv);float shine=exp(-dot(i.uv-float2(-.25,.35),i.uv-float2(-.25,.35))*8)*.07;float ripple=.008*sin(r*19-_Age*2)*exp(-r*2);return half4(_Tint.rgb*(.94+shine+ripple),i.color.a*_Alpha*_Tint.a);}
 ENDHLSL
 } }
}
