// One pass of a separable Gaussian blur (9 taps folded into 5 bilinear samples).
// _Direction.xy is the step between samples in UV units: (spread / width, 0) or (0, spread / height).
// Used by UI/ScreenBlur.cs through Graphics.Blit. Output alpha is forced to 1 so the result is opaque.
Shader "Hidden/UI/GaussianBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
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
            float4 _Direction;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 near = _Direction.xy * 1.3846153846;
                float2 far = _Direction.xy * 3.2307692308;

                fixed4 color = tex2D(_MainTex, i.uv) * 0.2270270270;
                color += tex2D(_MainTex, i.uv + near) * 0.3162162162;
                color += tex2D(_MainTex, i.uv - near) * 0.3162162162;
                color += tex2D(_MainTex, i.uv + far) * 0.0702702703;
                color += tex2D(_MainTex, i.uv - far) * 0.0702702703;
                color.a = 1;
                return color;
            }
            ENDCG
        }
    }
}
