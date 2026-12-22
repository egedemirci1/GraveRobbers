Shader "GraveRobbers/AxeSkillCard"
{
    Properties
    {
        _Burn ("Burn", Range(0,1)) = 0
        _Hammer ("Hammer", Float) = 0
        _Sword ("Sword", Float) = 0
        _Sickle ("Sickle", Float) = 0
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
            CBUFFER_START(UnityPerMaterial)
                float _Burn;
                float _Hammer;
                float _Sword;
                float _Sickle;
            CBUFFER_END

            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float4 pos : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos.xyz);
                o.uv = uv;
                return o;
            }
            float Hash(float2 p)
            {
                float3 a = frac(p.xyx*.1031);
                a += dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            float Noise(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                            lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }
            float Box(float2 p,float2 size)
            {
                float2 d=abs(p)-size;
                return length(max(d,0))+min(max(d.x,d.y),0);
            }
            float Ink(float d,float aa) { return 1-smoothstep(-aa,aa,d); }

            float3 PrintCard(float2 p,float aa)
            {
                float2 q=abs(p);
                float r=length(p);
                float angle=atan2(p.y,p.x);
                float grain=Hash(floor(p*180));
                float3 gold=float3(1,.59,.16)*(.73+.23*sin(6*p.y+3*p.x)+.15*grain);
                float3 base=lerp(float3(.022,.008,.045),float3(.036,.15,.19),saturate(1-r*.9));
                base*=.74+.24*Noise(p*9)+.18*grain;
                float rim=Box(p,float2(.83,1.33))-.08;
                float ornament=min(abs(rim)-.016,abs(rim+.066)-.006);
                float2 corner=q-float2(.72,1.21);
                ornament=min(ornament,abs(abs(corner.x)+abs(corner.y)-.115)-.015);
                ornament=min(ornament,length(corner)-.04);
                ornament=min(ornament,abs(r-.712)-.012);
                ornament=min(ornament,abs(r-.66)-.005);
                ornament=min(ornament,max(abs(r-.615)-.031,abs(sin(angle*24))-.24));
                float2 star=float2(q.x,abs(q.y-1.04));
                ornament=min(ornament,star.x*.96+star.y*.52-.092);
                ornament=min(ornament,max(abs(q.y-1.04)-.008,abs(q.x-.35)-.18));
                ornament=min(ornament,abs(length(float2(q.x-.27,q.y-.89))-.022)-.009);
                base=lerp(base,gold,Ink(ornament,aa));

                // Hatchet with wrapped haft, riveted socket and flared crescent edge.
                float2 a=float2(.82*p.x-.572*p.y,.572*p.x+.82*p.y);
                float haft=Box(a-float2(0,-.07),float2(.052,.666));
                float wrap=Box(a-float2(0,-.49),float2(.071,.23));
                float head=Box(a-float2(-.015,.386),float2(.18,.105));
                float2 h=a-float2(.09,.386);
                float blade=max(-h.x,max(abs(h.y)-.101-.72*h.x*h.x*2,
                                          length(h+float2(.19,0))-.59));
                if (_Hammer>.5)
                {
                    head=Box(a-float2(0,.37),float2(.36,.13))-.025;
                    blade=Box(float2(abs(a.x)-.36,a.y-.37),float2(.047,.152))-.014;
                    base*=float3(1.65,.69,.41);
                }
                if (_Sword>.5)
                {
                    haft=Box(a-float2(0,-.51),float2(.049,.23));
                    wrap=Box(a-float2(0,-.52),float2(.063,.15));
                    head=Box(a-float2(0,-.32),float2(.25,.043));
                    blade=max(max(abs(a.x)-.101+.043*a.y,abs(a.x)*2+a.y-.82),-.32-a.y);
                    base*=float3(.36,1.47,1.54);
                }
                if (_Sickle>.5)
                {
                    float2 s=float2(.84*p.x+.543*p.y,-.543*p.x+.84*p.y);
                    float2 stem=s-float2(-.26,-.32);
                    haft=Box(stem,float2(.042,.39));
                    wrap=Box(stem+float2(0,.065),float2(.061,.27));
                    head=Box(stem-float2(0,.32),float2(.085,.056));
                    float2 arc=s-float2(.11,.135);
                    blade=max(length(arc)-.444,.365-length(arc-float2(.079,-.115)));
                    blade=max(blade,-.04-s.y);
                    base=lerp(float3(.09,.008,.025),float3(.42,.022,.052),saturate(1-r));
                    base=lerp(base,gold,Ink(ornament,aa));
                }
                float silhouette=min(min(haft,wrap),min(head,blade));
                base=lerp(base,float3(.008,.005,.018),Ink(silhouette-.032,aa));
                float3 metal=lerp(float3(.28,.54,.62),float3(.97,1,1),saturate(.5+h.y*2+h.x));
                float edge=length(h+float2(.19,0));
                if(edge>.516) metal=float3(1.3,1.2,.85);
                float3 handle=gold*(wrap<0 ? .38+.45*step(.26,frac((a.y+.5*a.x)*13)) : 1);
                float3 pigment=lerp(handle,metal,Ink(min(head,blade),aa));
                if (_Hammer>.5 && head<0 && (abs(a.x)<.08 || abs(abs(a.x)-.26)<.018)) pigment=gold;
                if (_Sword>.5)
                {
                    if (blade<0) pigment=a.x<0 ? float3(.28,.75,.84) : float3(1,1.2,1.3);
                    if (head<0 || a.y<-.67) pigment=gold;
                }
                else if (_Sickle>.5)
                {
                    if (blade<0) pigment=lerp(float3(1,.32,.23),float3(1,.94,.8),saturate(p.y+.35));
                    if (head<0) pigment=gold;
                }
                else if(length(a-float2(0,.386))<.061) pigment=gold;
                base=lerp(base,pigment,Ink(silhouette,aa));
                return base;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=(i.uv-.5)*float2(3.6,6);
                float aa=max(.003,fwidth(p.x)*.65);
                float shape=Box(p,float2(.92,1.42))-.08;
                float paper=Ink(shape,aa);
                float3 print=PrintCard(p,aa);
                if (_Burn<=0) return half4(print,paper);

                float t=_Burn;
                float flow=Noise(p*float2(8,3)-float2(0,t*11));
                float rough=.34*(Noise(p*4)-.5)+.14*(Noise(p*15)-.5)+.045*(Noise(p*42)-.5);
                float d=1.79-3.72*t-p.y+rough-.09*p.x;
                float remains=paper*smoothstep(-aa,aa,d);
                float3 charred=lerp(float3(.037,.007,.002),print,smoothstep(.02,.17,d));
                float hot=exp(-abs(d)*21)*saturate(1-shape*22);
                float flame=max(0,1-abs(d+.09)/(.08+.45*flow*flow));
                flame*=saturate(1-shape*8)*smoothstep(-.04,.05,1.5-p.y+.21*flow);
                float heat=(hot+flame)*smoothstep(0,.065,t)*(1-smoothstep(.86,1,t));
                float2 cell=float2(p.x*13,(p.y-t*3.3)*7);
                cell.x+=sin(cell.y*1.4+t*8)*.24;
                float spark=Ink(length(frac(cell)-.5)-.12,aa*7)*step(.79,Hash(floor(cell)));
                spark*=smoothstep(.1,.5,-d)*saturate(1+d*.4)*saturate(1-abs(p.x)*.72);
                spark*=smoothstep(.03,.18,t)*(1-smoothstep(.76,1,t));
                float3 fire=lerp(float3(1.8,.13,.008),float3(3,1.74,.32),saturate(hot+spark));
                float alpha=max(remains,saturate(heat*1.8+spark));
                return half4(charred*remains+fire*(heat+spark),alpha);
            }
            ENDHLSL
        }
    }
}
