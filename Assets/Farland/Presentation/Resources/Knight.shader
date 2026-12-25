Shader "Farland/Knight"
{
    Properties
    {
        _MainTex ("Pose atlas", 2D) = "white" {}
        _Baked ("Original sword", Float) = 1
        _HammerTex ("Forged hammer", 2D) = "black" {}
        _Weapon ("Weapon", Float) = 0
        _Flash ("Impact", Range(0,1)) = 0
        _Appearance ("Normal, monochrome, shadow", Float) = 0
        _Daylight ("Field light", Float) = 0
        _Charge ("Skill light", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _HammerTex;
        float _Weapon, _Baked;
        float4 _CapeOffset;
        half _Flash, _Daylight, _Charge, _Appearance;
        struct Vertex
        {
            float4 vertex : POSITION;
            float2 texcoord : TEXCOORD0;
            float3 blade : TEXCOORD1;
        };
        struct Varyings
        {
            float4 vertex : SV_POSITION;
            float2 uv : TEXCOORD0;
            float height : TEXCOORD1;
            float3 blade : TEXCOORD2;
        };
        // Local coordinates run from the guard (0) to the original sword tip (1).
        half4 equipment(float3 p, float2 uv, half4 body)
        {
            float x = p.x, y = abs(p.y);
            if (_Baked > .5 && _Weapon < .5) return p.z > .5 ? half4(0,0,0,0) : body;
            if (p.z < .5)
            {
                if (_Baked > .5 && x > .025 && x < 1.06 && y < .105)
                {
                    body.a = 0;
                    // In the hurt cel the old blade crosses the cape. Fill only enclosed spans.
                    if (_CapeOffset.x != 0)
                    {
                        float2 centre = uv - p.y * _CapeOffset.xy;
                        half4 top = tex2Dlod(_MainTex,float4(centre-.12*_CapeOffset.xy,0,0));
                        half4 bottom = tex2Dlod(_MainTex,float4(centre+.12*_CapeOffset.xy,0,0));
                        if (min(top.a,bottom.a)>.65) body = lerp(top,bottom,.5+p.y/.24);
                    }
                }
                return body;
            }
            if (_Baked > .5 && x < -.03) return half4(0,0,0,0);
            // New actors have a closed fist. Leave the knuckles visible between
            // the two ends of the leather grip. Legacy art already has its own hilt.
            if (_Baked < .5 && x < .105)
            {
                half3 brass = lerp(half3(.49,.24,.075),half3(1,.84,.49),saturate(.62-p.y*6));
                bool edged = _Weapon < 1.5;
                float end = edged ? -.29 : -.37;
                if (x < -.045 && x > -.19) return half4(0,0,0,0);
                float d = max(max(end-x, x-.006),y-.037);
                half3 tint = frac(x*18) < .22 ? half3(.19,.08,.05) : half3(.37,.19,.11);
                float cap = length(float2(x-end,p.y))-.050;
                if (cap < d) { d=cap; tint=brass; }
                if (edged)
                {
                    float quillon = max(abs(x-.017-y*.21)-.032+y*.067, y-(_Weapon < .5 ? .165 : .12));
                    float boss = abs(x-.035)*.84+y-.083;
                    if (min(quillon,boss) < d)
                    {
                        d = min(quillon,boss);
                        tint = boss < -.045 ? half3(.12,.32,.55) : brass;
                    }
                }
                if(d < .012 || x < 0) {
                    float blend = max(.002,fwidth(d));
                    return half4(lerp(tint,half3(.14,.075,.09),smoothstep(-.017,-.004,d)), 1-smoothstep(-blend,blend,d));
                }
            }
            // Align the end of the leather grip with the hand. The same cutout casts the shadow.
            if (_Weapon > 1.5 && _Weapon < 2.5)
                return tex2D(_HammerTex, float2(.498 + p.y * .715, .165 + x * .715));
            half3 ink = half3(.16,.085,.12);
            half3 gold = half3(.96,.67,.28);
            half3 steel = p.y > 0 ? half3(.49,.53,.66) : half3(.99,.96,.88);
            half3 color = steel;
            float d;
            if (_Weapon < 1.5)
            {
                d = max(-x, max(y-.076, (x-(_Weapon < .5 ? 1 : .52))*.38+y));
                if (y < .012) color = gold;
            }
            else
            {
                float end = _Weapon < 3.5 ? 1.26 : .96;
                d = max(max(-x,x-end),y-.048);
                color = lerp(half3(.34,.13,.08),gold,saturate(1-y*27));
                if (x < .08 || abs(x-end+.11)<.034 || abs(x-.21)<.017) color = gold;
                else if (x < .2) color = half3(.26,.13,.16);
                if (_Weapon < 3.5)
                {
                    d = min(d,max(1.18-x,max(y-.105,y+(x-1.59)*.36)));
                    if (x>1.18) color = y<.016 ? gold : steel;
                }
                else
                {
                    float r = length(float2(x-1.06,y));
                    d = min(d,min(abs(r-.155)-.031,abs(x-1.06)*.69+y-.087));
                    if (x>.89) color = r>.115 ? gold :
                        (p.y>0 ? half3(.19,.46,.99) : half3(.55,1,1));
                }
            }
            float aa = max(.002,fwidth(d));
            return half4(lerp(color,ink,smoothstep(-.015,-.004,d)),1-smoothstep(-aa,aa,d));
        }
        ENDCG

        // Cast away from the lower sunset on the bridge or the high sun over the grass.
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex cast
            #pragma fragment shade
            Varyings cast(Vertex v)
            {
                float3 p = mul(unity_ObjectToWorld,v.vertex).xyz;
                Varyings o;
                o.height = max(p.y,0);
                p.xz += lerp(float2(-.32,-1.05),float2(.31,-.58),_Daylight)*o.height;
                p.y = .004;
                o.vertex = UnityWorldToClipPos(p);
                o.blade = v.blade;
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 shade(Varyings i) : SV_Target
            {
                half a = equipment(i.blade, i.uv, tex2Dbias(_MainTex,float4(i.uv,0,i.height*.65))).a;
                return half4(.035,.023,.1,a*saturate(.46-.2*i.height));
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex draw
            #pragma fragment paint
            Varyings draw(Vertex v)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.blade = v.blade;
                o.uv = v.texcoord.xy;
                o.height = v.vertex.y;
                return o;
            }
            half4 paint(Varyings i) : SV_Target
            {
                half4 c = equipment(i.blade, i.uv, tex2D(_MainTex,i.uv));
                c.a = smoothstep(.08,.87,c.a);
                c.rgb *= lerp(half3(.74,.72,.84),half3(1.07,1.04,1),saturate(i.height*.97));
                // Cyan light from the seal reaches the boots, cape hem and blade.
                half blade = i.blade.z > .5 || (i.blade.x > .045 && abs(i.blade.y) < .084);
                half light = max(blade * .88, .59 * saturate(1 - i.height));
                if (i.blade.z > .5 && _Weapon > 1.5 && _Weapon < 2.5) light *= .36;
                c.rgb += half3(.13,.59,.86) * (_Charge * light);
                if (_Appearance > .5) {
                    half luma = dot(c.rgb,half3(.22,.68,.10));
                    c.rgb = _Appearance > 1.5 ? lerp(half3(.05,.02,.17),half3(.63,.58,1),luma) : luma.xxx;
                }
                c.rgb = lerp(c.rgb,half3(1,.93,.78),_Flash);
                return c;
            }
            ENDCG
        }
    }
}
