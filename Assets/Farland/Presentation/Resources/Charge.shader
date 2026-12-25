Shader "Farland/Charge"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Glow; // seconds, light intensity, initial surge, ready
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Out vert(appdata_base v)
            {
                Out o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy*2-1;
                return o;
            }
            half4 frag(Out i):SV_Target
            {
                float r=length(i.uv);
                float aa=max(.002, fwidth(r));
                float a=atan2(i.uv.y,i.uv.x+.00001) + .53*_Glow.x;
                float d=abs(r-.784);
                // Fine filigree along a rotating band, lit on the ground plane behind the feet.
                float band=1-smoothstep(.008,.008+aa,d);
                float arcs=smoothstep(-.63,-.18,cos(6*a))*
                    (1-smoothstep(.009,.009+aa,abs(r-.64)));
                float diamond=abs(r-.708)+.12*abs(sin(a*4));
                float stars=1-smoothstep(.047,.047+aa,diamond);
                float ticks=step(0,cos(32*a))*(1-smoothstep(.028,.028+aa,abs(r-.717)));
                float bloom=exp2(-18*d) + .42*exp2(-6*abs(r-.65));
                float spark=pow(saturate(.5+.5*cos(3*a+_Glow.x)),7);
                float glyphs=saturate(band+_Glow.w*(.79*arcs+.40*ticks));
                float intensity=_Glow.y*(1+.32*_Glow.z);
                half3 col=half3(.015,.34,.75)*bloom*(.64+.8*spark);
                col+=half3(.18,.86,1)*glyphs;
                col=lerp(col,half3(1,.86,.49),stars*_Glow.w);
                return half4(col*intensity,saturate(.93*glyphs+.36*bloom+stars*_Glow.w)*_Glow.y);
            }
            ENDCG
        }
    }
}
