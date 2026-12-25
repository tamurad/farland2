Shader "Farland/Villager"
{
    Properties { _MainTex ("Gesture sheet", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _MainTex_ST, _MainTex_TexelSize, _Eyes;
        float4 _Shadow, _Tint;
        half _Blink;
        struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex contact
            #pragma fragment ambient
            Out contact(appdata_base v)
            {
                Out o;
                float4 p = float4(v.vertex.x*.74, .001, (v.vertex.y-.5)*.27, 1);
                o.pos = UnityObjectToClipPos(p);
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 ambient(Out i):SV_Target
            {
                float2 p = i.uv*2-1;
                return half4(.08,.06,.13,.52*pow(saturate(1-dot(p,p)),2));
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex shadow
            #pragma fragment shade
            Out shadow(appdata_base v)
            {
                Out o;
                float3 p = mul(unity_ObjectToWorld,v.vertex).xyz;
                p.xz += _Shadow.xy*p.y;
                p.y = .002;
                o.pos = UnityWorldToClipPos(p);
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 shade(Out i):SV_Target
            {
                half a = tex2Dbias(_MainTex, float4(TRANSFORM_TEX(i.uv,_MainTex),0,.75)).a;
                return half4(.09,.08,.19,a * (.53 - i.uv.y * .26) * _Shadow.z);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex draw
            #pragma fragment color
            #pragma target 3.0
            Out draw(appdata_base v)
            {
                Out o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            half3 eyelid(half3 base, float2 delta)
            {
                float y = delta.y+.026*delta.x*delta.x;
                float mask = saturate(7.4-abs(delta.x))*saturate(5.0-abs(y));
                half3 lid = (y>1.1 ? half3(.18,.10,.105) : half3(.87,.59,.42));
                return lerp(base,lid,mask);
            }
            half4 color(Out i):SV_Target
            {
                // Preserve hard pixel clusters as the camera pans over the map.
                float2 cell = (floor(i.uv * 96) + .5) / 96;
                half4 c = tex2Dlod(_MainTex, float4(TRANSFORM_TEX(cell,_MainTex),0,1.68));
                if (_Blink > .5)
                {
                    float2 uv = TRANSFORM_TEX(cell,_MainTex);
                    float2 pixel = float2(uv.x,1-uv.y)*_MainTex_TexelSize.zw;
                    if (_Eyes.x>0) c.rgb = eyelid(c.rgb, pixel-_Eyes.xy);
                    if (_Eyes.z>0) c.rgb = eyelid(c.rgb, pixel-_Eyes.zw);
                }
                c.a = smoothstep(.14,.78,c.a);
                c.rgb *= lerp(half3(.73,.76,.87),half3(1.10,1.06,1),smoothstep(0,.7,i.uv.y));
                c.rgb *= _Tint.rgb;
                return c;
            }
            ENDCG
        }
    }
}
