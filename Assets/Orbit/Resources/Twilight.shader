Shader "Orbit/Twilight"
{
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
                UNITY_INITIALIZE_OUTPUT(SkyVertex, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(input.vertex);
                o.ray = input.vertex.xyz;
                return o;
            }

            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float noise(float2 p)
            {
                float2 i = floor(p), t = frac(p);
                t = t * t * (3 - 2*t);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),t.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),t.x),t.y);
            }

            float3 landscape(float3 dir)
            {
                float2 uv = dir.xy / max(.05, dir.z);
                float height = max(0, dir.y);
                float3 dusk = lerp(float3(.21,.41,.58), float3(.67,.43,.56), saturate(dir.x+.5));
                float3 sky = lerp(float3(.022,.035,.092), dusk, exp(-height * 6.4));
                float cloud = noise(uv * float2(3,14)) + .4 * noise(uv * float2(7,32));
                sky += .065 * cloud * exp(-height * 3) * float3(.6,.65,1);

                float2 star = uv * 95;
                sky += step(.969, hash(floor(star))) * (1-smoothstep(.01,.135,length(frac(star)-.5)))
                    * smoothstep(.07,.38,height) * .68;
                float2 moon = uv - float2(.49,.374);
                sky += float3(.76,.79,1) * (.2 * exp(-19*length(moon))
                    + .86 * (1-smoothstep(.045,.047,length(moon))));
                sky -= float3(.55,.53,.52) * (1-smoothstep(.041,.045,length(moon-float2(.012,.008))))
                    * (1-smoothstep(.043,.046,length(moon)));

                for (int i=0; i<3; i++)
                {
                    float2 p = float2(uv.x*5, 11.7*i);
                    float ridge = .015 + (noise(p) + .36*noise(p*3) + .12*noise(p*11)) * (.142-.04*i);
                    float3 rock = lerp(dusk*.47, float3(.038,.063,.12), .45*i);
                    sky = lerp(sky, rock, 1-smoothstep(ridge-.002,ridge+.002, height));
                }
                return sky;
            }

            float4 frag(SkyVertex input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 dir = normalize(input.ray);
                float3 rgb = landscape(float3(dir.x, abs(dir.y), dir.z));
                if (dir.y < 0)
                {
                    // Perspective grid on a virtual floor at y = 0.
                    float2 ground = _WorldSpaceCameraPos.xz + dir.xz * _WorldSpaceCameraPos.y / max(.001,-dir.y);
                    float2 grid = abs(frac(ground*1.5-.5)-.5) / max(fwidth(ground*1.5), .0001);
                    float gridLine = 1-saturate(min(grid.x,grid.y));
                    float ring = abs(length(ground)-4.5);
                    float glow = .18*exp(-ring*38) + .04*exp(-ring*4);
                    rgb = float3(.025,.038,.075) + rgb*.24 +
                        float3(.4,.68,.94)*(glow+.085*gridLine*smoothstep(.07,.35,-dir.y));
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = GammaToLinearSpace(rgb);
                #endif
                return float4(rgb,1);
            }
            ENDCG
        }
    }
}
