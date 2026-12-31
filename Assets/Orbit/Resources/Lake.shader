Shader "Orbit/Lake"
{
    Properties
    {
        _Panorama ("Panorama", 2D) = "black" {}
        _Day ("Dawn", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _Panorama;
            half _Day;
            struct SkyInput
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct SkyVertex
            {
                float4 position : SV_POSITION;
                float3 ray : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            SkyVertex vert(SkyInput input)
            {
                SkyVertex o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(input.vertex);
                o.ray = input.vertex.xyz;
                return o;
            }

            half4 frag(SkyVertex input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 d = normalize(input.ray);
                float2 uv = float2(0.516 + atan2(d.x, d.z) * 0.15915494, 0.5 + asin(d.y) * 0.31830989);
                float3 light = tex2D(_Panorama, uv).rgb;
                float brightness = lerp(.095, .19, _Day);
                float3 color = light * brightness;
                // Compress highlights so the glass remains readable against bright sky.
                color = pow(saturate(color / (1.0 + color)), lerp(.68,.56,_Day));
                float warmth = smoothstep(.23, .53, color.r);
                float3 dusk = color * lerp(float3(.41,.69,1.18), float3(1.44,.95,1.19), warmth);
                float3 dawn = color * lerp(float3(.72,.85,1.15), float3(1.19,.88,.91), warmth);
                color = lerp(dusk, dawn, _Day);
                color += float3(.014,.028,.074);
                color *= lerp(.58, 1, smoothstep(-.47,.12,d.y));
                #ifndef UNITY_COLORSPACE_GAMMA
                color = GammaToLinearSpace(color);
                #endif
                return half4(color,1);
            }
            ENDCG
        }
    }
}
