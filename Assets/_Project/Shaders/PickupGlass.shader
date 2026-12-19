Shader "GraveRobbers/PickupGlass"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.32, 0.48, 0.54, 1)
        _Inside ("Interior opacity", Range(0,1)) = 0.56
        _Outside ("Exterior opacity", Range(0,1)) = 0.56
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Inside;
                half _Outside;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };
            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS);
                o.clip = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                return o;
            }
            half4 Frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 normal = normalize(i.normalWS) * IS_FRONT_VFACE(face, 1.0h, -1.0h);
                half rim = pow(1.0h - saturate(abs(dot(view, normal))), 3.0h);
                half3 ray = reflect(-view, normal);
                half3 sky = GlossyEnvironmentReflection(ray, 0.18h, 1.0h);
                half exterior = IS_FRONT_VFACE(face, 1.0h, 0.0h);
                half opacity = lerp(_Inside, _Outside, exterior);
                half3 tint = _Tint.rgb * (SampleSH(normal) + 0.1h);
                half3 color = lerp(tint, min(sky, 1.5h), 0.25h + rim * 0.45h);
                // A soft reflected band keeps the pane legible even against a uniform sky.
                float band = dot(ray, normalize(float3(0.84, -0.45, 0.3)));
                half sheen = 1.0h - smoothstep(0.0, 0.095, abs(band - 0.32));
                sheen += 0.55h * (1.0h - smoothstep(0.0, 0.022, abs(band - 0.45)));
                color += sheen * half3(0.24h, 0.30h, 0.34h) * saturate(sky.b + tint.b);
                return half4(color, saturate(opacity + rim * 0.25h));
            }
            ENDHLSL
        }
    }
}
