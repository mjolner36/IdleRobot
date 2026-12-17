Shader "Hidden/AnimationMontage/Studio"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Floor; // Ground center and inverse model size.
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 ray : TEXCOORD0;
            };

            Varyings Vert(float3 vertex : POSITION)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(vertex);
                output.ray = world - GetCameraPositionWS();
                output.positionCS = TransformWorldToHClip(world);
                output.positionCS.z = UNITY_RAW_FAR_CLIP_VALUE * output.positionCS.w;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float2 offset = (uv - float2(.5, .47)) * float2(1.3, 1.0);
                float light = exp2(-5.6 * dot(offset, offset));
                float3 color = lerp(float3(.105, .12, .145), float3(.29, .33, .38), light);

                // Intersect the view ray with the floor. Fade out near the horizon and below ground.
                float3 eye = (GetCameraPositionWS() - _Floor.xyz) * _Floor.w;
                float3 ray = normalize(input.ray);
                float2 floorXZ = eye.xz + ray.xz * eye.y / max(.001, -ray.y);
                float visibility = smoothstep(.01, .15, -ray.y) * smoothstep(.01, .15, eye.y);
                float radiusSq = dot(floorXZ, floorXZ);
                float2 cell = floorXZ * 4;
                float2 pixels = abs(frac(cell + .5) - .5) / max(fwidth(cell), .0001);
                float grid = 1 - smoothstep(.0, .95, min(pixels.x, pixels.y));
                color += .064 * visibility * grid * exp2(-.95 * radiusSq);

                float2 contact = floorXZ * float2(1, 1.35);
                float shadow = .34 * exp2(-7 * radiusSq) + .53 * exp2(-22 * dot(contact, contact));
                color *= 1 - visibility * shadow;

                #ifndef UNITY_COLORSPACE_GAMMA
                    color = SRGBToLinear(color);
                #endif
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
