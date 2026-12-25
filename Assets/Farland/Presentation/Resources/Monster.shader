Shader "Farland/Monster"
{
    Properties
    {
        _MainTex ("Cel atlas", 2D) = "white" {}
        _Paint ("Flash, opacity, shadow", Vector) = (0,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Name "FieldShadow"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex cast
            #pragma fragment shade
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST, _Paint;
            struct Projection { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float height:TEXCOORD1; };
            Projection cast(appdata_base v)
            {
                Projection o;
                float3 p=mul(unity_ObjectToWorld, v.vertex).xyz;
                o.height=max(0,p.y);
                p.xz+=float2(.31,-.58)*o.height;
                p.y=.004;
                o.vertex=UnityWorldToClipPos(p);
                o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
                return o;
            }
            half4 shade(Projection i):SV_Target
            {
                half a=tex2Dbias(_MainTex,float4(i.uv,0,i.height*.75)).a;
                return half4(.035,.023,.1,saturate(a-.08)*saturate(.46-.2*i.height)*_Paint.y);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST, _Paint;
            struct Varyings { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                if (_Paint.z > .5)
                {
                    float2 delta = 2*i.uv - 1;
                    float r=dot(delta,delta);
                    return half4(.07,.048,.125,.77*exp2(-4*r)*(1-smoothstep(.76,1,r))*_Paint.y);
                }
                half4 col=tex2D(_MainTex,i.uv);
                col.a = saturate((col.a-.09)*1.15)*_Paint.y;
                if (_Paint.w > .5) {
                    half luma=dot(col.rgb, half3(.22,.68,.10));
                    half3 gold=lerp(half3(.22,.065,.014),half3(1.37,.99,.31),luma);
                    gold+=smoothstep(.69,.94,luma)*half3(.25,.28,.56);
                    col.rgb=_Paint.w > 1.5 ? luma.xxx : gold;
                }
                col.rgb=lerp(col.rgb,half3(1,.94,.83),_Paint.x);
                return col;
            }
            ENDCG
        }
    }
}
