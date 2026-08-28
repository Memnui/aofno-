Shader "Hidden/GaussianBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BlurSize ("Blur Size", Float) = 1.0
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100
        
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            
            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };
            
            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };
            
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            float _BlurSize;
            
            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }
            
            fixed4 frag (v2f i) : SV_Target
            {
                float2 texelSize = _MainTex_TexelSize.xy * _BlurSize;
                
                // 9-tap Gaussian blur
                fixed4 col = fixed4(0, 0, 0, 0);
                
                col += tex2D(_MainTex, i.uv + float2(-texelSize.x, texelSize.y)) * 0.0625;
                col += tex2D(_MainTex, i.uv + float2(0, texelSize.y)) * 0.125;
                col += tex2D(_MainTex, i.uv + float2(texelSize.x, texelSize.y)) * 0.0625;
                
                col += tex2D(_MainTex, i.uv + float2(-texelSize.x, 0)) * 0.125;
                col += tex2D(_MainTex, i.uv) * 0.25;
                col += tex2D(_MainTex, i.uv + float2(texelSize.x, 0)) * 0.125;
                
                col += tex2D(_MainTex, i.uv + float2(-texelSize.x, -texelSize.y)) * 0.0625;
                col += tex2D(_MainTex, i.uv + float2(0, -texelSize.y)) * 0.125;
                col += tex2D(_MainTex, i.uv + float2(texelSize.x, -texelSize.y)) * 0.0625;
                
                return col;
            }
            ENDCG
        }
    }
}