Shader "FalTarot/Print"
{
    Properties { _MainTex("Ink",2D)="white"{} _Foil("Gilding",Float)=0 _Glow("Selected",Float)=0 _Clock("Seconds",Float)=0 }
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
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float _Foil,_Glow,_Clock;
            half4 frag(Varyings i):SV_Target
            {
                float2 uv=i.uv;
                float3 N=normalize(i.normalWS);
                float3 V=normalize(i.viewWS);
                
                float3 ink=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
                float mask=smoothstep(.075,.52,ink.r-ink.b)*_Foil;
                float3 R=reflect(-V,N);
                float k=uv.x+.48*uv.y-1.0+1.15*R.x+.46*R.y+.5*sin(_Clock*.73);
                float streak=exp(-34*k*k)+.8*exp(-600*(k+.12)*(k+.12));
                float light=.76+.31*saturate(dot(N,normalize(float3(-.2,.53,-1.))));
                float frame=min(min(uv.x,1.-uv.x)*.59,min(uv.y,1.-uv.y));
                float3 gold=float3(.92,.51,.13)*(.67+.34*uv.y+.2*sin(uv.x*10.+R.y*4.));
                float3 c=lerp(ink*light,gold,1.-smoothstep(.006,.010,frame));
                c+=float3(.94,.63,.24)*mask*(.13+.66*streak);
                c+=float3(.13,.11,.46)*_Foil*(streak*.19+pow(1.-saturate(dot(N,V)),3.)*.52);
                c+=_Glow*float3(1.,.57,.14)*exp(-45*frame);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
