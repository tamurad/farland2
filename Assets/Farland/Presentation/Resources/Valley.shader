Shader "Farland/Valley"
{
    Properties
    {
        _MainTex ("Valley", 2D) = "black" {}
        _Framing ("Aspect, yaw, pitch, focus", Vector) = (.5625,0,0,0)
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
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Framing;
            struct Varyings { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float w = _Framing.x;
                float extent = max(.58,w*1.10) * (1 + .043*_Framing.w);
                float2 uv = (i.uv-float2(.5,.612))*float2(w,1)/extent;
                float margin = .499-.5*w/extent;
                uv += float2(.5+clamp(_Framing.y,-margin,margin),.49+_Framing.z);
                half3 col = tex2D(_MainTex,uv).rgb;
                col = lerp(col,half3(.068,.062,.13),smoothstep(.77,1.01,uv.y));
                return half4(col * (1-.14*_Framing.w),1);
            }
            ENDCG
        }
    }
}
