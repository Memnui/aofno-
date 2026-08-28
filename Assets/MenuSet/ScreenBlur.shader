Shader "Hidden/ScreenBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BlurSize ("Blur Size", Range(0, 15)) = 0
    }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _BlurSize;

            // Однопроходный блюр 3x3 с гауссо-подобными весами
            fixed4 frag(v2f_img i) : SV_Target
            {
                if (_BlurSize <= 0.001)
                    return tex2D(_MainTex, i.uv);

                float2 texel = _MainTex_TexelSize.xy * _BlurSize;

                static const float2 offsets[9] = {
                    float2(-1,-1), float2(0,-1), float2(1,-1),
                    float2(-1, 0), float2(0, 0), float2(1, 0),
                    float2(-1, 1), float2(0, 1), float2(1, 1)
                };
                static const float weights[9] = {
                    1, 2, 1,
                    2, 4, 2,
                    1, 2, 1
                };

                fixed4 sum = fixed4(0,0,0,0);
                float weightSum = 0;

                for (int k = 0; k < 9; k++)
                {
                    sum += tex2D(_MainTex, i.uv + offsets[k] * texel) * weights[k];
                    weightSum += weights[k];
                }

                return sum / weightSum;
            }
            ENDCG
        }
    }
}
