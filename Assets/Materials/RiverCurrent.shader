Shader "Amazon/River Current"
{
    Properties
    {
        [Normal] _BumpMap("Surface ripples", 2D) = "bump" {}
        _Shallow("Sediment", Color) = (.45,.38,.24,1)
        _Deep("Channel", Color) = (.16,.245,.19,1)
        _WaterTier("Quality", Range(0,2)) = 1
        [HideInInspector] _Wader("Player", Vector) = (0,0,0,0)
        [HideInInspector] _Rain("Rain", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep;
                float4 _Wader;
                float _WaterTier, _Rain;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.positionCS = TransformWorldToHClip(o.world);
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.uv = uv;
                return o;
            }

            half2 Slope(float2 uv)
            {
                return UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,uv)).xy;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Ribbon UVs follow each bend. The mesh extends beyond the carved banks.
                float time = _Time.y;
                float2 flow = i.uv * float2(7, 2.8) - float2(0,time*.22);
                half2 slope = Slope(flow);
                float depth = 1.6 * saturate(1 - abs(i.uv.x-.5)*3);
                if (_WaterTier > .5)
                {
                    slope += .54 * Slope(flow.yx*1.77 + float2(.15,-.035)*time).yx;
                    float raw = SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS));
                    float bed = LinearEyeDepth(raw, _ZBufferParams);
                    float eye = -TransformWorldToView(i.world).z;
                    depth = max(0, bed-eye) * max(.08, GetWorldSpaceNormalizeViewDir(i.world).y);
                    float2 delta = i.world.xz-_Wader.xy;
                    float radius = length(delta);
                    slope += delta/max(.01,radius)*sin(radius*18-time*9)*saturate(1-radius*.48)*_Wader.z;
                    if (_WaterTier > 1.5 && _Rain > .01)
                    {
                        float2 grid = i.world.xz*1.8;
                        float2 cell = floor(grid);
                        float seed = frac(sin(dot(cell,float2(17.1,63.9)))*4375.8);
                        float2 offset = frac(grid)-.35-.3*float2(seed,frac(seed*31));
                        float phase = frac(time*1.8+seed);
                        float ring = saturate(1-abs(length(offset)-phase*.34)*34);
                        slope += offset*ring*(1-phase)*_Rain*5;
                    }
                }
                half3 n = normalize(half3(slope.x*.23,1,slope.y*.23));
                half3 v = GetWorldSpaceNormalizeViewDir(i.world);
                Light sun = GetMainLight();
                half3 sky = max(SampleSH(half3(0,1,0)),half3(.015,.023,.034));
                half3 light = sky + sun.color*saturate(sun.direction.y)*.55;
                half3 water = lerp(_Shallow.rgb,_Deep.rgb,smoothstep(0,1.4,depth))*light;
                half fresnel = .035 + .6*Pow4(1-saturate(dot(n,v)));
                water = lerp(water,sky,fresnel);
                half shine = saturate(dot(reflect(-sun.direction,n),v));
                water += sun.color*pow(shine,96)*.38;
                half foam = (1-smoothstep(.02,.26,depth))*smoothstep(.15,.7,abs(slope.x));
                water = lerp(water,light*.72,foam*.6);
                return half4(MixFog(water,i.fog),lerp(.18,.99,smoothstep(0,.64,depth)));
            }
            ENDHLSL
        }
    }
}
