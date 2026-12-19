Shader "GraveRobbers/MenuBackdrop"
{
    Properties
    {
        [PerRendererData] _MainTex ("Video", 2D) = "white" {}
        _Glass ("Quiet radio glass", 2D) = "black" {}
        _Dim ("Headlight dim", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Glass;
            float _Dim;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                // UV origin is bottom left. Keep the chapel and dashboard untouched.
                float2 p = i.uv;
                float l = length((p - float2(.43,.625)) / float2(.105,.048));
                float r = length((p - float2(.62,.625)) / float2(.105,.048));
                float mask = 1 - smoothstep(.25, 1.3, min(l,r));
                c.rgb *= 1 - _Dim * mask;
                // The source clip contains a rolling flare. Restore just the glass
                // from the clean first frame, preserving the animated bezel lamps.
                float2 q = abs((p - float2(.513,.245)) * float2(1920,1080)) - float2(372,150);
                float edge = length(max(q,0)) + min(max(q.x,q.y),0) - 42;
                float glass = 1 - smoothstep(-9,5,edge);
                c.rgb = lerp(c.rgb, tex2D(_Glass,p).rgb, glass);
                return c * i.color;
            }
            ENDCG
        }
    }
}

