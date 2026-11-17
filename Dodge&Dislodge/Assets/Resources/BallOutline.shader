// Lần sửa 016: dark outline around the ball (inverted hull). Draws only the back faces of a slightly larger copy of the
// ball mesh in one flat colour, so a navy rim shows around the ball from any angle. Unlit, opaque, no shadows.
Shader "DodgeDislodge/BallOutline"
{
    Properties { _Color("Color", Color) = (0.1137, 0.2, 0.3882, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Front
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct A { float4 position:POSITION; };
            struct V { float4 position:SV_POSITION; };
            V vert(A a) { V o; o.position = TransformObjectToHClip(a.position.xyz); return o; }
            half4 frag(V i):SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
