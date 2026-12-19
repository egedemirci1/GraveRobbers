Shader "GraveRobbers/RadioSelection"
{
    Properties { [PerRendererData] _MainTex ("Lettering", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Beam;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float roundedBox(float2 p, float2 halfSize, float radius)
            {
                float2 q = abs(p) - halfSize + radius;
                return length(max(q, 0)) + min(max(q.x, q.y), 0) - radius;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 size = float2(832,400);
                float2 uv = i.uv - .5;
                float2 p = uv * size;
                float glass = 1 - smoothstep(-18, 0, roundedBox(p, float2(412,190), 43));
                float2 lens = uv * (1 + .032 * uv.yx * uv.yx);
                float2 st = lens + .5;
                float2 xy = lens * size;
                // The cursor moves independently. Keep the entire line at one intensity.
                float row = clamp(round((116 - xy.y) / 78), 0, 3);
                float y = 116 - row * 78;
                float focus = 1 - smoothstep(0, 76, abs(y - _Beam.x));
                float trail = _Beam.z * (1 - smoothstep(0, 76, abs(y - _Beam.y)));

                // Soften the pixel grid with a small, symmetric diffusion kernel.
                float2 dx = float2(1.35 / size.x, 0);
                float2 dy = float2(0, 1.35 / size.y);
                float ink = tex2D(_MainTex,st).r * .56;
                ink += .11 * (tex2D(_MainTex,st+dx).r + tex2D(_MainTex,st-dx).r
                            + tex2D(_MainTex,st+dy).r + tex2D(_MainTex,st-dy).r);
                float nearGlow = tex2Dlod(_MainTex,float4(st,0,3)).r;
                float farGlow = tex2Dlod(_MainTex,float4(st,0,4.6)).r;
                float glow = (nearGlow * .19 + farGlow * .15) * (.15 + focus + .24 * trail);

                float2 cursor = xy - float2(-372, _Beam.x);
                float arrow = abs(cursor.x + abs(cursor.y) * .82 - 5) - 4;
                float dist = max(arrow, abs(cursor.y) - 14);
                float marker = 1 - smoothstep(-1.6, 1.6, dist);
                glow += .17 * exp2(-length(cursor) / 9);
                float alpha = max(ink, marker);
                float3 hue = lerp(float3(.27,.73,.47), float3(.59,1,.73), max(marker,focus));
                hue *= 1 - .14 * dot(uv,uv);
                #ifndef UNITY_COLORSPACE_GAMMA
                hue = GammaToLinearSpace(hue);
                #endif
                float3 rgb = hue * alpha + float3(.055,1,.35) * glow * (1-alpha);
                return float4(rgb,alpha) * glass;
            }
            ENDCG
        }
    }
}
