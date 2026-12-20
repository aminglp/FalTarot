Shader "FalTarot/Shadow"
{
    Properties { _Glow("Glow",Float)=0 _Lift("Height",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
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
            float _Glow,_Lift;
            half4 frag(Varyings i):SV_Target
            {
                float2 uv=i.uv;
                float3 N=normalize(i.normalWS);
                float3 V=normalize(i.viewWS);
                
                float2 d=abs(uv-.5)-float2(.30,.32);
                float sdf=length(max(d,0.))-.034;
                float a=1.-smoothstep(-.02,.089+_Lift*.078,sdf);
                float halo=exp(-max(0.,sdf)*38.)*_Glow;
                return half4(lerp(float3(.003,.0002,.009),float3(1.,.52,.083),halo),a*(.78-.31*_Lift));
            }
            ENDHLSL
        }
    }
}
