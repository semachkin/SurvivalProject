Shader "Custom/InvisibleShader"
{
    SubShader
    {
        Tags { "Queue"="Geometry-1" "RenderType"="Opaque" }
        
        Pass
        {
            ColorMask 0
            ZWrite Off
            
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            float4 vert(float4 vertex : POSITION) : SV_POSITION
            {
                return UnityObjectToClipPos(vertex);
            }
            
            half4 frag() : SV_Target
            {
                return half4(0,0,0,0);
            }
            ENDCG
        }
    }
}
