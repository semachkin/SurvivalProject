Shader "Custom/WaterShader"
{
    Properties
    {
        _WaterColor ("Water Color", Color) = (0, 0.5, 0.7, 1)
        _DeepColor ("Deep Color", Color) = (0, 0.5, 0.7, 1)
        _FoamColor ("Foam Color", Color) = (1,1,1,1)
        _DeepRange ("Deep Range", Range(1, 50)) = 50
        _FoamRange ("Foam Range", Range(0.001, 1)) = 0.1
        _TrailSpeed ("Trail Speed", Float) = 1
        _TrailRange ("Foam Trail Range", Range(0.5, 2)) = 1
        _TrailFrequency ("Trail Frequency", Range(1, 20)) = 10
        _ReflectionStrength ("Reflection Strength", Range(0, 1)) = 0.5

        _WaveDistance ("Wave Distance", Float) = 50
        _G ("Gravity", Float) = 9.8
        _Wave1 ("Wave 1", Vector) = (1,0,0.13,10)
        _Wave2 ("Wave 2", Vector) = (0,1,0.1,5)
        _Wave3 ("Wave 3", Vector) = (1,1,0.1,5)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _CameraDepthTexture;

            float4 _WaterColor;
            float4 _DeepColor;
            float4 _FoamColor;
            float _FoamRange;
            float _TrailRange;
            float _DeepRange;
            float _ReflectionStrength;
            float _TrailFrequency;
            float _TrailSpeed;

            float _G;
            float4 _Wave1;
            float4 _Wave2;
            float4 _Wave3;
            float _WaveDistance;

            struct v2f
            {
                float4 screenPos : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD2;
            };

            float3 GerstnerWave (float4 wave, float3 pos, float3 worldPos, inout float3 basisFront, inout float3 basisRight) {
                float dist = distance(_WorldSpaceCameraPos, worldPos.xyz);
                float mul = step(dist, _WaveDistance);

                float2 dir = normalize(wave.xy) * mul;
                float wk = 2 * UNITY_PI / wave.w;
                float c = sqrt(_G / wk);
                float x = (dot(dir, pos.xz) - _Time.y * c) * wk * mul;
                float a = mul * wave.z / wk;
            
                float3 set = float3(
				    dir.x * (a * cos(x)),
				    a * sin(x),
				    dir.y * (a * cos(x))
			    );

                basisFront += normalize(float3(
                    1 - dir.x * dir.x * (wave.z * sin(x)), 
                    dir.x * (wave.z * cos(x)), 
                    -dir.x * dir.y * (wave.z * sin(x))
                ));
                basisRight += normalize(float3(
                    - dir.x * dir.y * (wave.z * sin(x)), 
                    dir.y * (wave.z * cos(x)), 
                    1 - dir.y * dir.y * (wave.z * sin(x))
                ));

                return set;
            }

            v2f vert (appdata_full v)
            {
                float3 base = v.vertex.xyz;
                float3 p = base;
                float3 basisFront = 0;
                float3 basisRight = 0;
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;

                p += GerstnerWave(_Wave1, base, worldPos, basisFront, basisRight);
                p += GerstnerWave(_Wave2, base, worldPos, basisFront, basisRight);
                p += GerstnerWave(_Wave3, base, worldPos, basisFront, basisRight);

                float3 newnormal = normalize(cross(basisFront, basisRight));

                v.normal = newnormal;
			    v.vertex.xyz = p;
                
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = worldPos;
                o.screenPos = ComputeScreenPos(o.pos);
                o.normal = normalize(UnityObjectToWorldNormal(v.normal));

                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {                
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos.xyz);
                float3 reflDir = reflect(-viewDir, i.normal);

                float3 skyColor = DecodeHDR(UNITY_SAMPLE_TEXCUBE(unity_SpecCube0, reflDir), unity_SpecCube0_HDR);

                float sceneDepth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screenPos)));
                float waterDepth = LinearEyeDepth(i.screenPos.z / i.screenPos.w);

                float diff = abs(sceneDepth - waterDepth);

                float w_x = ((cos(_TrailFrequency * diff - _Time.x * _TrailSpeed) + 1) * (max(_TrailRange - diff, 0))/_TrailRange)/2;
                float f_x = -(1/_FoamRange) * diff + 1;
                float mask = max(w_x, f_x);

                float4 baseColor = lerp(_WaterColor, _DeepColor, smoothstep(0, _DeepRange, diff));
                baseColor.rgb = lerp(baseColor.rgb, skyColor, _ReflectionStrength);

                float4 col = lerp(baseColor, _FoamColor, mask);

                return col;
            }

            ENDCG
        }
    }
}
