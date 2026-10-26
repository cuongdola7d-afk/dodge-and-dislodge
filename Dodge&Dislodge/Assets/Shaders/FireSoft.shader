Shader "DodgeDislodge/FireSoft" { SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent"} Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct A{float4 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};V vert(A a){V o;o.p=TransformObjectToHClip(a.p.xyz);o.c=a.c;o.uv=a.uv;return o;}half4 frag(V i):SV_Target{float r=length(i.uv*2-1);return half4(i.c.rgb,i.c.a*(1-smoothstep(.25,1,r)));}
ENDHLSL
} } }
