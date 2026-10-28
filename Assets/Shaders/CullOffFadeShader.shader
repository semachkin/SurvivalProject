Shader "Custom/Backface_Fade" 
{
    Properties 
    {
        _Color ("Color", Color) = (1,1,1,0.5)
        _MainTex ("Albedo", 2D) = "white" {}
        _TexStrength ("Texture Strength", Range(0, 1)) = 1
        [NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _Alpha ("Alpha", Range(0, 2)) = 1.0
        _Normal ("Normal", Range(0, 2)) = 1.0
    }
    SubShader 
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        LOD 200

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        sampler2D _BumpMap;
        half _TexStrength;
        half _Glossiness;
        half _Metallic;
        half _Alpha;
        half _Normal;
        fixed4 _Color;

        struct Input 
        { 
            float2 uv_MainTex; 
        };

        void surf (Input IN, inout SurfaceOutputStandard o) 
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;

            o.Albedo = lerp(_Color, c, _TexStrength);

            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _Normal);

            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;

            o.Alpha = 1 - (1 - c.a) * _Alpha;
        }

        ENDCG

        Cull Front
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0
        ENDCG

        Cull Back
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0
        ENDCG
    }
    FallBack "Transparent/VertexLit"
}
