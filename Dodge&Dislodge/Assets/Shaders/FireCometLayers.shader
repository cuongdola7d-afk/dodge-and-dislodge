Shader "DodgeDislodge/FireCometLayers"
{
    Properties { [HideInInspector] _FlameTime("Gameplay time", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _FlameTime;
            CBUFFER_END
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(A a) { V o; o.p=TransformObjectToHClip(a.p.xyz); o.uv=a.uv; return o; }
            half4 frag(V i):SV_Target
            {
                float x=i.uv.x, y=i.uv.y*2-1, time=_FlameTime;
                // Advection towards the tail, not a rigid oscillating sprite.
                float flow=x*15-time*11;
                float rootWidth=lerp(.44,.65,smoothstep(0,.16,x))*(1-smoothstep(.25,.72,x));
                rootWidth*=1+.07*sin(flow)+.05*sin(x*29-time*7);
                float field=rootWidth-abs(y-.035*sin(flow*.7)*smoothstep(0,.25,x))-.12*smoothstep(.65,.75,x);
                [unroll] for(int j=0;j<4;j++)
                {
                    float phase=j*2.17;
                    float length=.72+.16*sin(time*(3.1+j*.43)+phase);
                    float u=saturate((x-.10)/(length-.10));
                    float lane=(j-1.5)*.265;
                    float curl=sin(u*5.5-time*(4+j*.34)+phase)*.19*u;
                    float center=lane*smoothstep(.08,.5,x)+curl;
                    float width=(.22+.025*sin(flow+phase))*pow(saturate(1-u),.65);
                    width*=smoothstep(.04,.18,x)*(1-smoothstep(length-.035,length,x));
                    float tongue=width-abs(y-center)-.18*smoothstep(length-.02,length+.02,x);
                    tongue-=.08*pow(saturate(sin(x*32-time*(7+j*.6)+phase)),6)*smoothstep(.45,.8,x);
                    // Smooth union gives one flame, rather than separate color planes.
                    float h=saturate(.5+.5*(tongue-field)/.075);
                    field=lerp(field,tongue,h)+.075*h*(1-h);
                }
                float alpha=smoothstep(-.025,.025,field)*(1-smoothstep(.91,1,x));
                float inward=saturate(field/.24);
                float packet=pow(saturate(.5+.5*sin(flow+sin(y*7-time*3))),3);
                float heat=inward*(1-smoothstep(.1,.65,x))+.45*packet*inward*(1-smoothstep(.7,.9,x));
                half3 edge=half3(1,.12,.012), middle=half3(1,.47,.018), core=half3(1,.94,.55);
                half3 color=lerp(edge,middle,smoothstep(.02,.42,inward));
                color=lerp(color,core,smoothstep(.52,.94,heat));
                return half4(color,alpha*.97);
            }
            ENDHLSL
        }
    }
}
