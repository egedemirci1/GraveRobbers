Shader "GraveRobbers/ShotGlow"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Vertex { float4 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings Vert(Vertex v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.color = v.color;
                o.uv = v.uv * 2 - 1;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half glow = saturate(1 - dot(i.uv, i.uv));
                return half4(i.color.rgb * 2.5, i.color.a * glow * glow);
            }
            ENDHLSL
        }
    }
}
