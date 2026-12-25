Shader "Farland/Bridge"
{
    Properties
    {
        _MainTex ("Masonry", 2D) = "white" {}
        _Blue ("Blue feet", Vector) = (0,0,0,0)
        _Red ("Red feet", Vector) = (0,0,0,0)
        _Impact ("Strike light", Vector) = (0,0,0,0)
        _Wave ("Shockwave radius and strength", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Blue, _Red, _Impact, _Wave;

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 p : TEXCOORD1;
                float4 tint : COLOR0;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.p = v.vertex.xz;
                o.tint = v.color;
                return o;
            }
            float contact(float2 p,float4 actor)
            {
                float2 d = p - actor.xz;
                float2 f = float2(abs(d.x)-actor.w,d.y)*float2(6,12);
                d *= float2(1.6,5.6);
                float occlusion = .75*exp2(-dot(d,d))+.91*exp2(-dot(f,f));
                return occlusion * saturate(1-actor.y*3);
            }
            float inlay(float r, float radius, float width, float pixel)
            {
                return 1-smoothstep(width,width+pixel,abs(r-radius));
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 stone = tex2D(_MainTex,i.uv).rgb;
                half3 colour = stone*i.tint.rgb;
                float2 p = i.p;
                float r = length(p);
                float aa = max(.001,fwidth(r));
                if (i.tint.a > .5)
                {
                    // Broken gilt bands set into the stone, not a screen-space circle.
                    float rings = inlay(r,1.62,.012,aa)+inlay(r,1.70,.004,aa);
                    float2 n = p/max(r,.0001);
                    for (int j=0;j<4;j++) n = float2(n.x*n.x-n.y*n.y,2*n.x*n.y);
                    float diamonds = 1-smoothstep(.066,.066+aa,abs(r-1.66)+abs(n.y)*.12);
                    float patina = smoothstep(.16,.56,stone.r);
                    colour = lerp(colour,half3(1,.72,.29),saturate(rings+diamonds)*patina*.69);

                    // Warm glints at grazing angles along the sunset's reflection.
                    float glint = exp2(-abs(p.x-.58)*2.4) * smoothstep(-2,2,p.y);
                    colour *= lerp(half3(.51,.55,.76),half3(1.35,1.05,.93),smoothstep(-2.0,1.7,p.y));
                    colour += half3(1,.62,.29)*glint*(.15+.58*patina);
                    colour *= 1-.54*saturate(contact(p,_Blue)+contact(p,_Red));
                    float2 delta = p-_Impact.xy;
                    float wave = abs(length(delta)-_Wave.x);
                    float ripple = _Wave.y * (.55*exp2(-wave*10) + .68*exp2(-wave*65));
                    colour += lerp(half3(.16,.66,1),half3(1,.38,.08),_Impact.w)
                            * (_Impact.z*exp2(-dot(delta,delta)*1.8)+ripple*(.52+patina));
                    colour *= 1-.44*smoothstep(2.88,3.52,p.y);
                }
                else
                {
                    colour += half3(.11,.061,.067);
                }
                return half4(colour,1);
            }
            ENDCG
        }
    }
}
