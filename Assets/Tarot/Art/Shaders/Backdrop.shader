Shader "FalTarot/Backdrop"
{
    Properties {
        _Hand("Corrected sleeve",2D)="black"{}
        _Reader("Seer",2D)="black"{}
        _Gesture("Pointer",2D)="black"{}
         _MainTex("Tent",2D)="white"{} _Table("Table",2D)="white"{} _Mix("Reading",Float)=0 _Clock("Seconds",Float)=0 _Mobile("Portrait",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 normalWS:TEXCOORD1; float3 viewWS:TEXCOORD2; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(w);
                o.viewWS=GetCameraPositionWS()-w;
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);
                o.uv=v.uv;
                return o;
            }
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Table); SAMPLER(sampler_Table);
            TEXTURE2D(_Hand); TEXTURE2D(_Reader); TEXTURE2D(_Gesture);
            float _Mix,_Clock,_Mobile,_Ratio,_Cut,_Invite,_Sweep,_Reach,_FlameSway,_FireTime;
            float4 _Pose;
            #include "Candlelight.hlsl"

            float3 Salon(float2 p)
            {
                float3 c = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(p.x,1-p.y)).rgb;
                if (_Mobile > .5)
                {
                    float2 pixel = p*float2(941,1672);
                    Candle(c,pixel,float3(36,784,41),.5);
                    Candle(c,pixel,float3(873,785,29),1.7);
                    Candle(c,pixel,float3(916,740,36),4.3);
                }
                else
                {
                    float2 pixel = p*float2(1672,941);
                    Candle(c,pixel,float3(28,492,55),.5);
                    Candle(c,pixel,float3(1593,358,37),1.7);
                    Candle(c,pixel,float3(1643,311,40),4.3);
                }
                float2 pos = (p-float2(.5,_Pose.x+_Pose.z))*float2(_Ratio,1);
                float s = sin(_Pose.w), cs = cos(_Pose.w);
                float2 local = mul(float2x2(cs,-s,s,cs),pos)/_Pose.y+float2(.5,1);
                float4 seer = SAMPLE_TEXTURE2D(_Reader,sampler_MainTex,float2(local.x,1-local.y));
                float2 shadow = (p-float2(.5,_Pose.x-.015))*float2(_Ratio*3.8,24);
                c *= 1-.64*exp(-dot(shadow,shadow));
                float2 gem = (local-float2(.81,.324));
                float sparkle = pow(saturate(.5+.5*sin(_Clock*2.15)),10.);
                seer.rgb += float3(1,.61,.24)*sparkle*exp(-900*dot(gem,gem));
                float2 light = (local-float2(.50,.83))*float2(1,1.25);
                seer.rgb += float3(.16,.095,.34)*(.86+.14*sin(_Clock*3))*exp(-22*dot(light,light));
                return lerp(c,seer.rgb,seer.a*step(0,min(min(local.x,local.y),min(1-local.x,1-local.y))));
            }
            float3 Table(float2 p)
            {
                float2 pixel = p*lerp(float2(1672,941),float2(941,1672),_Mobile);
                float3 c = SAMPLE_TEXTURE2D(_Table,sampler_Table,float2(p.x,1-p.y)).rgb;
                float2 patch = lerp(pixel,(pixel-float2(139,1481))/.667+float2(210,134),_Mobile);
                float2 mask = abs((patch-float2(228,156))/float2(127,101));
                float blend = 1-smoothstep(.82,1.,max(mask.x,mask.y));
                float3 hand = SAMPLE_TEXTURE2D(_Hand,sampler_Table,float2(patch.x/1672,1-patch.y/941)).rgb;
                c = lerp(c,hand,blend);
                TableLights(c,pixel);
                c *= lerp(.76,.42,_Cut);
                if (_Cut>.5)
                {
                    float2 delta = (p-float2(.5,0))*float2(_Ratio,1);
                    float swing = _Sweep*min(.22,.227*_Ratio);
                    float reach = _Reach*_Invite + .007*sin(_Clock*3.65);
                    float2 finger = delta-float2(swing,reach);
                    c += float3(.39,.13,.61)*_Invite*exp(-225*dot(finger,finger));
                    float a = -.37*_Sweep;
                    float2 v = mul(float2x2(cos(a),sin(a),-sin(a),cos(a)),finger)/
                               float2(_Reach*.74,_Reach*1.11) + float2(.466,.977);
                    float4 arm = SAMPLE_TEXTURE2D(_Gesture,sampler_MainTex,float2(v.x,1-v.y));
                    float inside = step(0,min(min(v.x,v.y),min(1-v.x,1-v.y)));
                    c = lerp(c,arm.rgb,inside*arm.a);
                }
                return c;
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 uv=i.uv;
                float2 p=float2(uv.x,1-uv.y);
                float3 color;
                [branch] if (_Mix>.5) color=Table(p);
                else color=Salon(p);
                color*=1.-.33*smoothstep(.35,.76,length(uv-.5));
                color*=.78+.22*smoothstep(.0,.21,min(uv.y,1.-uv.y));
                float2 g=(uv+float2(.015*sin(_Clock*.6+uv.y*8),-_Clock*.016))*float2(12.,9.);
                float seed=frac(sin(dot(floor(g),float2(76.53,43.89)))*4532.);
                float dust=length(frac(g)-(.16+.68*float2(seed,frac(seed*3.47))));
                color+=float3(1,.57,.17)*(.22+.22*sin(_Clock*1.6+seed*50.))*(.5*exp(-34.*dust)+1.-smoothstep(.0,.014,dust));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
