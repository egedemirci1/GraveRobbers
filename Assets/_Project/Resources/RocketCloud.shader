Shader "GraveRobbers/RocketCloud"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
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

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031, .1030, .0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float radius = dot(i.uv, i.uv);
                clip(1 - radius);
                float2 p = i.uv * 3 + float2(0, -_Time.y * .8);
                half billow = .55 * Noise(p) + .3 * Noise(p * 2.3) + .15 * Noise(p * 5.1);
                half density = smoothstep(.05, .55, .52 - radius + billow * .65);
                half heat = saturate((i.color.r - i.color.b) * 2);
                half3 tint = i.color.rgb * (.45 + billow * 1.35) * (1 + heat * 1.7);
                return half4(tint, density * i.color.a);
            }
            ENDHLSL
        }
    }
}
