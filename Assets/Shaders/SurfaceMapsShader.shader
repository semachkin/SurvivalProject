Shader "Custom/Surface_Maps"
{
    Properties
    {
        [KeywordEnum(Diffuse, RGB Mask)] _Mode ("Render Mode", Float) = 0

        _MainColor ("Main Color", Color) = (1,1,1,1)
        _MainTex ("Diffuse", 2D) = "black" {}
        [NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        [NoScaleOffset] _RoughnessMap ("Roughness Map", 2D) = "white" {}
        _RoughnessIntensity ("Roughness Multiplier", Range(0, 4)) = 1.0
        _Metallic ("Metallic", Range(0, 1)) = 0.0

        [NoScaleOffset] _rgbmTex1 ("RGB Mask 1", 2D) = "black" {}

        _ColR1 ("Red Color 1", Color) = (1,0,0,1)
        _ColG1 ("Green Color 1", Color) = (0,1,0,1)
        _ColB1 ("Blue Color 1", Color) = (0,0,1,1)

        _ColR1Fac ("Red Color 1 Factor", Range(0, 1)) = 1
        _ColG1Fac ("Red Color 1 Factor", Range(0, 1)) = 1
        _ColB1Fac ("Red Color 1 Factor", Range(0, 1)) = 1

        [NoScaleOffset] _rgbmTex2 ("RGB Mask 2", 2D) = "black" {}

        _ColR2 ("Red Color 2", Color) = (1,0,0,1)
        _ColG2 ("Green Color 2", Color) = (0,1,0,1)
        _ColB2 ("Blue Color 2", Color) = (0,0,1,1)

        _ColR2Fac ("Red Color 1 Factor", Range(0, 1)) = 1
        _ColG2Fac ("Red Color 1 Factor", Range(0, 1)) = 1
        _ColB2Fac ("Red Color 1 Factor", Range(0, 1)) = 1
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        #pragma shader_feature _MODE_DIFFUSE _MODE_RGB_MASK

        sampler2D _MainTex;
        sampler2D _BumpMap;
        sampler2D _RoughnessMap;

        sampler2D _rgbmTex1;
        sampler2D _rgbmTex2;

        struct Input
        {
            float2 uv_MainTex;
        };

        fixed4 _MainColor;
        half _RoughnessIntensity;
        half _Metallic;

        fixed3 _ColR1, _ColG1, _ColB1, _ColR2, _ColG2, _ColB2;
        half _ColR1Fac, _ColG1Fac, _ColB1Fac, _ColR2Fac, _ColG2Fac, _ColB2Fac;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = _MainColor;

            #if _MODE_DIFFUSE

            float4 maintex = tex2D(_MainTex, IN.uv_MainTex);

            c.rgb = lerp(c.rgb, maintex.rgb, maintex.a);

            #endif

            float3 rgbm2 = tex2D(_rgbmTex2, IN.uv_MainTex);

            float sum2 = rgbm2.r * _ColR2Fac + rgbm2.g * _ColG2Fac + rgbm2.b * _ColB2Fac;
            float3 sumcol2 = _ColR2 * rgbm2.r * _ColR2Fac + _ColG2 * rgbm2.g * _ColG2Fac + _ColB2 * rgbm2.b * _ColB2Fac;
            float3 mixcol2 = sumcol2/max(sum2, 0.001f);

            c.rgb = lerp(c.rgb, mixcol2, saturate(sum2));

            float3 rgbm1 = tex2D(_rgbmTex1, IN.uv_MainTex);

            float sum1 = rgbm1.r * _ColR1Fac + rgbm1.g * _ColG1Fac + rgbm1.b * _ColB1Fac;
            float3 sumcol1 = _ColR1 * rgbm1.r * _ColR1Fac + _ColG1 * rgbm1.g * _ColG1Fac + _ColB1 * rgbm1.b * _ColB1Fac;
            float3 mixcol1 = sumcol1/max(sum1, 0.001f);

            c.rgb = lerp(c.rgb, mixcol1, saturate(sum1));


            o.Albedo = c.rgb;
            o.Alpha = c.a;

            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));

            half roughness = (1 - tex2D(_RoughnessMap, IN.uv_MainTex)) * _RoughnessIntensity;
            
            o.Smoothness = saturate(roughness);
            
            o.Metallic = _Metallic; 
        }
        ENDCG
    }
    FallBack "Diffuse"
}
