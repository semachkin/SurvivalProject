Shader "Skybox/SimpleGradient"
{
    Properties
    {
        _ColorBottom ("Color Bottom", Color) = (0.1, 0.1, 0.2, 1.0)
        _ColorTop ("Color Top", Color) = (0.7, 0.8, 0.9, 1.0)
        _Exponent ("Gradient Sharpness", Range(0.1, 10.0)) = 1.0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off 
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 viewDir : TEXCOORD0;
            };

            fixed4 _ColorBottom;
            fixed4 _ColorTop;
            float _Exponent;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.viewDir = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 dir = normalize(i.viewDir);
            
                float mask = dir.y * 0.5 + 0.5;
                
                mask = pow(mask, _Exponent);

                fixed4 finalColor = lerp(_ColorBottom, _ColorTop, mask);

                return finalColor;
            }
            ENDCG
        }
    }
}
