Shader "Farland/Square"
{
    Properties
    {
        _MainTex ("Town", 2D) = "white" {}
        [HideInInspector] _PreviousTex ("Previous light", 2D) = "white" {}
        [HideInInspector] _Blend ("Light transition", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" }
        Pass
        {
            Cull Off ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _PreviousTex;
            float4 _Window, _Fountain, _LightSource;
            float _Focus, _Clock, _Blend;
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Out vert(appdata_base v)
            {
                Out o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            // Five white petals around an ochre heart. The blossoms ride the basin's slow current.
            half3 blossom(half3 baseColor, float2 p, float phase)
            {
                float angle = _Clock*.15 + phase;
                float2 center = float2(.74*cos(angle), .12*sin(angle));
                float2 v = (p-center)*float2(15,18);
                float dist2 = dot(v,v);
                if (dist2 > 1.7) return baseColor;
                float petals = cos(5*atan2(v.y,v.x) - angle*3);
                half3 color = lerp(half3(.99,.66,.1),half3(1,.99,.90),smoothstep(.055,.115,dist2));
                return lerp(baseColor*.82,color,1-smoothstep(.54,.87,dist2-.21*petals));
            }
            half4 frag(Out i):SV_Target
            {
                float2 map = float2(i.uv.x,1-i.uv.y)*_Window.zw+_Window.xy;
                float2 grid = float2(640,800);
                float2 p = (floor(map*grid)+.5)/grid;
                // Keep the square in focus, with a softer valley and foreground eaves.
                float defocus = smoothstep(.24,.47,abs(p.y-.51));
                float border = max(0, abs(p.x-.5)-.5);
                float2 uv = float2(p.x,1-p.y);
                uv.x = 1-abs(1-abs(uv.x));
                float lod = lerp(.13,2.35,defocus) + _Focus*2.7 + saturate(border*22)*4;
                half3 col = tex2Dlod(_MainTex,float4(uv,0,lod)).rgb;
                if (_Blend < 1)
                    col = lerp(tex2Dlod(_PreviousTex,float4(uv,0,lod)).rgb, col, _Blend);
                if (_Focus < .5)
                {
                    // Broken sunlight and the changing glint of the two fountain basins.
                    if (_Fountain.z > 0)
                    {
                        float2 pool = (p-_Fountain.xy)/max(.0001,_Fountain.z);
                        float2 basin = pool*float2(1,6.14);
                        float water = 1-smoothstep(.66,1,dot(basin,basin));
                        float sparkle = sin(455*p.x+_Clock*3+cos(245*p.y))*sin(744*p.y-_Clock*5+sin(p.x*361));
                        col += half3(.32,.53,.59)*water*smoothstep(.6,1,sparkle);
                        float2 tier = (pool+float2(0,.385))*float2(2.16,3.4);
                        float foam = smoothstep(.38,.78,cos(329*p.y-8*_Clock+sin(504*p.x)));
                        col += float3(.18,.21,.24)*(1-smoothstep(.5,1,dot(tier,tier)))*foam*smoothstep(.65,.93,col.b);
                        if (_Fountain.w > .5 && abs(pool.x)<1 && abs(pool.y)<.24)
                        {
                            col = blossom(col, pool, .2);
                            col = blossom(col, pool, 1.34);
                            col = blossom(col, pool, 2.16);
                            col = blossom(col, pool, 4.3);
                            col = blossom(col, pool, 5.1);
                        }
                    }
                    // TownPeriod: morning, day, evening, night.
                    float period = _LightSource.z;
                    float ray = (period == 3 ? 1-p.x : p.x)-.42*p.y;
                    float shaft = pow(saturate(.5+.5*cos(ray*34+sin(ray*53+_Clock*.19))),5);
                    if (period == 1)
                    {
                        // A thin layer of dawn mist moving across the far side of the square.
                        float haze = saturate(1-abs(p.y-.37)*4.7)*(.55+.38*cos(13*ray-_Clock*.22));
                        col = lerp(col,half3(1,.96,.88), haze*.17);
                        col += half3(.14,.12,.075)*shaft*saturate(.95-p.y);
                    }
                    else if (period == 2)
                        col += half3(1,.82,.49)*(.085*shaft+.028)*saturate(1.1-p.x-.55*p.y);
                    else if (period == 3)
                        col += half3(.19,.088,.039)*shaft*saturate(.44+p.x-.9*p.y);
                    else
                    {
                        // Windows and lanterns shimmer independently beneath the moonlight.
                        float lamp = smoothstep(.15,.52,col.r-col.b) * smoothstep(.34,.72,col.r);
                        col += half3(.05,.06,.11)*shaft*saturate(.78-p.y);
                        col += half3(.12,.085,.035)*lamp*(.66+.34*sin(_Clock*3.2+p.x*86+p.y*44));
                    }
                    if (_LightSource.y > 0)
                    {
                        float2 delta = (p-_LightSource.xy)*float2(23,20);
                        float flame = sin(6*_Clock)+.41*sin(14*_Clock);
                        float glow = saturate(1-dot(delta,delta));
                        col += half3(.47,.20,.035)*glow*glow*(.67+.32*flame);
                    }
                    col = lerp(col, floor(col*37+.5)/37,.62);
                }
                else col = col * half3(.55,.56,.66) + half3(.033,.036,.069);
                float edge = length((i.uv-.5)*float2(1.1,1));
                col *= 1 - .36*smoothstep(.42,.8,edge);
                col *= 1 - .74*smoothstep(0,.09,border);
                return half4(col,1);
            }
            ENDCG
        }
    }
}
