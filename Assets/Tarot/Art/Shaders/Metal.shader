Shader "FalTarot/Metal"
{
    Properties {  }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Cull Off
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
            
            half4 frag(Varyings i):SV_Target
            {
                float2 uv=i.uv;
                float3 N=normalize(i.normalWS);
                float3 V=normalize(i.viewWS);
                
                float3 R=reflect(-V,N);
                float shade=.33+.35*max(0.,dot(N,normalize(float3(.3,1.,-.6))))+.21*sin(8.*R.x+2.*R.y);
                float rim=pow(saturate(1.-abs(dot(N,V))),3.);
                float shine=pow(abs(dot(R,normalize(float3(.9,.4,-.54)))),9.);
                float3 metal=float3(.95,.44,.09)*shade+float3(1.,.8,.34)*(shine+.22*rim);
                if(uv.y>.535 && uv.y<.684){
                    float2 motif=float2(frac(uv.x*22.)-.5,(uv.y-.60)*7.);
                    float diamond=abs(motif.x)+abs(motif.y);
                    metal=lerp(float3(.085,.012,.056),float3(.88,.52,.11),1.-smoothstep(.26,.32,diamond));
                    if(diamond<.19)metal=float3(.42,.065,.93);
                }
                if(uv.y>.25 && uv.y<.38) metal*=.32;
                return half4(metal,1);
            }
            ENDHLSL
        }
    }
}
