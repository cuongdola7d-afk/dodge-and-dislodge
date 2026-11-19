Shader "DodgeDislodge/ItemPickupMarker"
{
    Properties { _Fade("Fade", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Fade;
            CBUFFER_END
            struct A { float4 position:POSITION; float4 color:COLOR; };
            struct V { float4 position:SV_POSITION; float4 color:COLOR; };
            V vert(A a) { V o; o.position=TransformObjectToHClip(a.position.xyz); o.color=a.color; return o; }
            half4 frag(V i):SV_Target { return half4(i.color.rgb, i.color.a * _Fade); }
            ENDHLSL
        }
    }
}
