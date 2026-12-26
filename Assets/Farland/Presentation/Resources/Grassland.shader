Shader "Farland/Grassland"
{
    Properties
    {
        _MainTex ("Field panorama", 2D) = "white" {}
        _PlaceArt ("Encounter landscape", 2D) = "black" {}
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
            sampler2D _MainTex;
            sampler2D _PlaceArt;
            float4 _PlaceRect;
            float4 _Scene;  // inverted forest, monochrome, fog, stopped time
            float4 _Atmosphere;  // moon, water, gold, crimson
            float4 _Storm;  // time, field top, field height, height / width
            float4 _Window;
            float4 _Light;
            float _Underground;
            float4 _Stage; // Horizontal/vertical UV per metre, contact line
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 ray:TEXCOORD1; };
            Out vert(appdata_base v)
            {
                Out o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.ray=mul(unity_ObjectToWorld,v.vertex).xyz-_WorldSpaceCameraPos;
                return o;
            }
            // A pair of planes meet 1.5m behind the fighters. Raycast against the same
            // world-space floor as their projected shadows, even during a lunge or shake.
            float2 stageUV(float3 ray)
            {
                float3 eye = _WorldSpaceCameraPos;
                float wall = (1.5 - eye.z) / max(.001,ray.z);
                float floorHit = eye.y / max(.001,-ray.y);
                float3 hitWorld = eye + ray * min(wall,floorHit);
                float depth = 1 + .12 * hitWorld.z;
                float v = _Stage.z - (.14 * hitWorld.z + hitWorld.y * _Stage.y) / depth;
                // Extend only the nearest strip of ground on very tall phones.
                if (v > .898)
                    v = .898 + .10 * (1 - abs(frac((v - .898) * 5) * 2 - 1));
                return float2(.5 + hitWorld.x * _Stage.x / depth, abs(v));
            }

            // A fork follows a fixed, jagged channel during its leader and
            // return stroke. Only the next discharge gets a new path.
            float knot(float v)
            {
                v = frac(v * .1031);
                v *= v + 33.33;
                return frac(v * (v + v)) - .5;
            }
            float zig(float v, float seed)
            {
                float k = floor(v) + seed;
                return lerp(knot(k),knot(k+1),frac(v));
            }
            float channel(float t, float seed)
            {
                return zig(t*7,seed)*.18 + zig(t*15,seed+22)*.084
                     + zig(t*37,seed+57)*.035 + zig(t*79,seed+111)*.014;
            }
            half3 arc(float d, float energy, float width)
            {
                // Antialias steep kinks independently of the wider, amber glow.
                float stroke = clamp(.68*fwidth(d), width, 3.0*width);
                float r = abs(d)/width;
                return (half3(1,.53,.065)*(.48*exp2(-r*.20)+.16*exp2(-r*.048))
                      + half3(1,1,1.2)*(1-smoothstep(.35,1.6,abs(d)/stroke))) * energy;
            }
            half3 storm(half3 view, float2 uv)
            {
                // _Storm is zero on every other field. Stay behind actors,
                // floating numbers, encounter signs and the HUD.
                UNITY_BRANCH if (_Storm.z <= 0) return view;
                float h = (1-uv.y-_Storm.y)/_Storm.z;
                UNITY_BRANCH if (h < 0 || h > .85) return view;
                float time = _Storm.x;
                float beat = (time+.14)*.68;
                float index = fmod(floor(beat), 128.0);
                float phase = frac(beat);
                float dir = frac(index*.5) < .5 ? 1 : -1;
                float seed = 17+index*173;
                float flash = .88*(1-smoothstep(.1,.39,phase))
                            + .52*saturate(1-abs(phase-.31)*11);
                float energy = (.57+flash)*(1-smoothstep(.68,.98,phase));
                float depth = 1-smoothstep(0,.8,h);
                // Indigo shadows give daylight scenery contrast without
                // flashing the whole frame or recolouring the sprites.
                view *= 1-half3(.60,.66,.34)*depth;
                float landing = .50 + .09*knot(seed+13);
                float t = h/landing;
                float aspect = _Storm.w;
                float endX = .5 + knot(seed+82)*.22;
                float x = (uv.x-endX)*dir/aspect;
                float slant = min(.29,.25/aspect);
                float axis = x - (t-1)*slant;
                // Skip the procedural branches outside the strike region.
                UNITY_BRANCH if (t > 1.21 || abs(axis) > .62 || energy <= 0) return view;
                float dist = axis - channel(t,seed);
                float tip = saturate(phase*13.0);
                float reveal = (1-smoothstep(tip,tip+.033,t)) * (1-smoothstep(.92,1.03,t));
                // A bright front travels back up the channel after contact.
                reveal *= 1 + .52*saturate(1-abs(t+phase*4.2-1.41)*5);
                float width = max(.0024,1.4/(_ScreenParams.y*_Storm.z));
                half3 light = arc(dist, reveal, width*(1.22-.43*t));
                // The side forks start exactly on the parent channel.
                [unroll] for (int j=0; j<3; j++)
                {
                    float fork = .21+.205*j;
                    float u = (t-fork)/(.42-.056*j);
                    UNITY_BRANCH if (u <= 0 || u >= 1) continue;
                    float slope = j==1 ? -.24 : .2;
                    float lane = channel(fork,seed) + slope*u
                        + channel(u,seed+187+17*j)*min(.45, u*3);
                    float power = saturate(u*32) * saturate(1.65*(1-u)) * reveal;
                    light += arc(axis-lane,power*.95,width*.61);
                }
                float foot = x-channel(1,seed);
                float ground = exp2(-length(float2(foot*9,(h-landing)*32)));
                light += half3(1,.67,.21) * ground * tip;
                return view + light*energy;
            }

            half4 frag(Out i):SV_Target
            {
                float2 p=float2(i.uv.x,1-i.uv.y)*_Window.zw+_Window.xy;
                // Each special place is a complete environment, including the foreground.
                // Its horizon tracks the same camera anchor that keeps shadows underfoot.
                if (_PlaceRect.z>0)
                {
                    float2 q = _Stage.z > 0 ? stageUV(i.ray) : p;
                    float2 tile = _PlaceRect.xy + saturate(q)*_PlaceRect.zw;
                    half3 view = tex2Dlod(_PlaceArt,float4(tile,0,.24+.55*_Light.y)).rgb;
                    float edge = length((q-.5)*float2(1.1,.9));
                    view *= 1-.25*smoothstep(.32,.69,edge)-.13*_Light.y;
                    if (_Scene.y>.5)
                        view=lerp(dot(view,half3(.22,.68,.10)).xxx,half3(1,1,1),.18);
                    if (_Scene.z>.5)
                    {
                        half haze=.19+.09*sin(q.x*10+sin(q.y*21)+_Light.x*.37)+.06*cos(q.y*16+_Light.x*.53);
                        view=lerp(view,half3(.67,.79,.87),haze);
                    }
                    return half4(storm(view,i.uv),1);
                }
                if (_Scene.x>.5) p.y=1-p.y;
                float time=_Light.x;
                float ray = p.x*.98-p.y*.34;
                float shaft=pow(saturate(.5+.5*cos(ray*36+sin(ray*79+time*.28))),6);
                float focus=smoothstep(.175,.38,abs(p.y-.58));
                float2 uv=float2(1-abs(1-abs(p.x)),1-p.y);
                half3 col=tex2Dlod(_MainTex,float4(uv,0,.03+1.60*focus+_Light.y*.48)).rgb;
                if (_Underground > .5)
                {
                    // Light from the fissure, glints in the ore and moving ripples on the lake.
                    float rim=saturate((col.b-col.r)*1.8);
                    float caustic=sin(p.y*325+time*1.7+sin(p.x*63+time));
                    float water=smoothstep(.44,.48,p.y)*(1-smoothstep(.506,.53,p.y));
                    col+=half3(.36,.81,1)*(.055*shaft+.018)*saturate(1-p.y);
                    col+=half3(.08,.73,1)*rim*(.034*sin(p.x*42-time*1.8)+.085*water*caustic);
                    col+=half3(1,.59,.16)*saturate(col.r-col.b)*(.06+.043*sin(time*4.7+p.x*15));
                }
                else
                    col+=half3(1,.84,.55)*(.08*shaft+.026)*saturate(1-p.x*.73-p.y*.51);
                float edge=length((i.uv-.5)*float2(1.04,1));
                col*=1-.21*smoothstep(.36,.73,edge)-.07*_Light.y;
                // When a special foe arrives, shift the distant landscape while the
                // actors keep their local colors and contact shadows.
                if (_Light.z > 0)
                {
                    half3 dusk=lerp(half3(.19,.32,.57),half3(.72,.41,.23),_Light.w);
                    half3 beam=lerp(half3(.29,.62,1),half3(1,.62,.16),_Light.w);
                    float glow=pow(saturate(.5+.5*cos(ray*84-time*2.3+sin(ray*190))),5);
                    half3 evening=col*dusk+beam*(.036+glow*.125)*(1-i.uv.y*.55);
                    col=lerp(col,evening,_Light.z);
                }
                // Light the scenery behind the actors, preserving the road's value
                // contrast for footsteps and shadows. The normal field is unchanged.
                if (_Atmosphere.x>.5)
                {
                    half value=dot(col,half3(.22,.68,.10));
                    half road=1-smoothstep(.04,.27,abs(p.y-.635));
                    half3 night=half3(.025,.035,.123)+half3(.20,.33,.54)*value;
                    half moonlight=road*(.21+.18*shaft)+.18*smoothstep(.55,.92,value);
                    col=night*(.64+.36*road)+half3(.28,.54,.84)*moonlight*value;
                }
                else if (_Atmosphere.y>.5)
                {
                    half wave=sin(p.y*240+sin(p.x*48+time)+time*1.7);
                    half shore=smoothstep(.45,.62,p.y);
                    col=col*half3(.43,.77,.93)+half3(.03,.15,.19)*(.58+shore);
                    col+=half3(.44,.80,1)*saturate(wave-.78)*shore*(.35+shaft);
                }
                else if (_Atmosphere.z>.5)
                    col=col*half3(1.06,.73,.45)+half3(.24,.10,.034)*(.52+shaft);
                else if (_Atmosphere.w>.5)
                    col=col*half3(.82,.30,.48)+half3(.31,.042,.075)*(.42+shaft);
                if (_Scene.y>.5) col=lerp(dot(col,half3(.22,.68,.10)).xxx,half3(1,1,1),.36);
                if (_Scene.z>.5) {
                    half haze=.53+.14*sin(p.x*10+sin(p.y*21)+time*.37)+.12*cos(p.y*16+time*.53);
                    col=lerp(col,half3(.67,.79,.87),haze);
                }
                if (_Scene.w>.5) col*=half3(.50,.64,.91);
                return half4(storm(col,i.uv),1);
            }
            ENDCG
        }
    }
}
