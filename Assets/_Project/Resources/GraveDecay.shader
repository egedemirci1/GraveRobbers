Shader "GraveRobbers/GraveDecay"
{
    Properties
    {
        _Variant ("Variant",Float) = 0
        _Eye ("Eye height",Float) = 2.43
        _Impact ("Impact",Float) = 0
        _NightStrength ("Night eye glow",Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Variant, _Eye, _Impact, _NightStrength;
            CBUFFER_END
            struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float3 rest:TEXCOORD2; half4 tint:COLOR; };
            struct Output
            {
                float4 clip:SV_POSITION;
                float3 rest:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half4 tint:COLOR;
                float3 world:TEXCOORD2;
                half fog:TEXCOORD3;
            };
            Output Vert(Input v)
            {
                Output o;
                o.world = TransformObjectToWorld(v.vertex.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.fog = ComputeFogFactor(o.clip.z);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.tint = v.tint;
                o.rest = v.rest;
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx*float3(.1031,.1137,.0973));
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float Noise(float2 p)
            {
                float2 a = floor(p), b = smoothstep(0,1,frac(p));
                return lerp(lerp(Hash(a),Hash(a+float2(1,0)),b.x),
                    lerp(Hash(a+float2(0,1)),Hash(a+1),b.x),b.y);
            }
            half4 Frag(Output i):SV_Target
            {
                float3 p = i.rest;
                float2 uv = p.xy + p.z*float2(.28,.12) + _Variant;
                half grain = Noise(uv*178);
                half dirt = Noise(uv*12)*.53 + Noise(uv*41)*.32 + grain*.15;
                half3 albedo = i.tint.rgb*(.58+.61*dirt);
                float2 face = float2(p.x,p.y-_Eye);
                half frontal = smoothstep(.115,.195,p.z);
                half sockets = length((float2(abs(face.x)-.043,face.y))*float2(17,26));
                half hollow = (1-smoothstep(.34,1.14,sockets))*frontal;
                half chin = length(float2(face.x,face.y+.145)*float2(10,7));
                half stain = max(frontal*(1-smoothstep(.35,1.32,chin)),
                    1-smoothstep(.06,.34,length(p.xy-float2(.13*sin(_Variant*4),2.09))));
                half streaks = Noise(uv*float2(115,9));
                half wounds = smoothstep(.74,.85,dirt*.72+streaks*.24+stain*.41);
                albedo *= 1-.83*hollow;
                albedo *= .55+.45*smoothstep(.06,.58,p.y);
                albedo = lerp(albedo,half3(.33,.064,.046)*(.28+grain),wounds);
                half3 n = normalize(i.normal);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 light = max(SampleSH(n),.14)+sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation;
                half3 rgb = albedo*albedo*light;
                rgb += _Impact*half3(.24,.034,.017)*(1-.45*dirt);
                if(i.tint.a>.91)
                    rgb = half3(1.55,.69,.16)*(1+saturate(_NightStrength)*3.4);
                return half4(MixFog(rgb,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
