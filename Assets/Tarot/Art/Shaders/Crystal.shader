Shader "FalTarot/Crystal"
{
    Properties { _Clock("Seconds",Float)=0 _Pulse("Charge",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Cull Back
            HLSLPROGRAM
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
            float _Clock,_Pulse;
            half4 frag(Varyings i):SV_Target
            {
                float2 uv=i.uv;
                float3 N=normalize(i.normalWS);
                float3 V=normalize(i.viewWS);
                
                float t=_Clock*.31;
                float2 p=N.xy;
                float rim=pow(1.-saturate(dot(N,V)),.54);
                float2 q=p*2.1;
                float n=0.;
                [unroll] for(int j=1;j<=6;j++){
                    q=mul(float2x2(.81,-.59,.59,.81),q)*1.48;
                    q+=.64*sin(q.yx+t+j);
                    n+=sin(q.x+t)*cos(q.y-t*.6)/j;
                }
                float band=exp(-abs(p.y-.38*p.x+.26*n)*3.);
                float3 c=lerp(float3(.009,.002,.095),float3(.38,.034,.93),saturate(.41+.58*n));
                c=lerp(c,float3(.066,.69,1.4),band);
                c+=float3(.53,.87,1.)*pow(band,4.)+float3(.42,.06,.69)*rim;
                c+=float3(.9,.69,1.)*(pow(rim,5.)+exp(-abs(rim-.58)*42.)*.52);
                float2 h=(p-float2(-.37,.64))*float2(1.,1.4);
                c+=exp(-dot(h,h)*30.)*float3(1.7,1.36,1.6);
                c+=pow(saturate(1.-length(p-float2(.62,.44))),22.)*.93;
                float2 cell=(p+.014*q)*38.+float2(.33*t,.54*t);
                float speck=frac(sin(dot(floor(cell),float2(23.35,77.13)))*5463.);
                float2 spot=frac(cell)-.5;
                c+=pow(speck,16.)*exp(-dot(spot,spot)*28.)*float3(.85,.96,1.3);
                c+=float3(.83,.43,1.)*_Pulse;
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
