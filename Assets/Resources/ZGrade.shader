// Screen effect: color grading, light bloom, vignette, film grain, chromatic aberration.
Shader "Hidden/ZGrade"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Sat, _Contrast, _Vig, _Grain, _Seed, _Hurt, _Bloom;
            float4 _Tint;

            float3 Glow(float2 uv, float2 o)
            {
                float3 s = tex2D(_MainTex, uv + float2(o.x, 0)).rgb
                         + tex2D(_MainTex, uv - float2(o.x, 0)).rgb
                         + tex2D(_MainTex, uv + float2(0, o.y)).rgb
                         + tex2D(_MainTex, uv - float2(0, o.y)).rgb
                         + tex2D(_MainTex, uv + o).rgb
                         + tex2D(_MainTex, uv - o).rgb
                         + tex2D(_MainTex, uv + float2(o.x, -o.y)).rgb
                         + tex2D(_MainTex, uv + float2(-o.x, o.y)).rgb;
                s *= 0.125;
                return max(s - 0.62, 0.0);
            }

            float4 frag (v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float2 d = uv - 0.5;
                float ca = (0.0008 + _Hurt * 0.006) * dot(d, d) * 4.0;

                float3 c;
                c.r = tex2D(_MainTex, uv + d * ca * 2.0).r;
                c.g = tex2D(_MainTex, uv).g;
                c.b = tex2D(_MainTex, uv - d * ca * 2.0).b;

                if (_Bloom > 0.0)
                {
                    float2 t = _MainTex_TexelSize.xy;
                    c += (Glow(uv, t * 3.0) + Glow(uv, t * 8.0)) * _Bloom;
                }

                float l = dot(c, float3(0.299, 0.587, 0.114));
                c = lerp(float3(l, l, l), c, _Sat);
                c = (c - 0.5) * _Contrast + 0.5;
                c *= _Tint.rgb;

                // hurt: red and washed out
                c = lerp(c, float3(l, l * 0.25, l * 0.25) * 1.3, saturate(_Hurt) * 0.5);

                float vig = 1.0 - saturate(dot(d, d) * _Vig * 2.4);
                c *= vig;

                float r = frac(sin(dot(uv * _ScreenParams.xy + _Seed, float2(12.9898, 78.233))) * 43758.5453);
                c += (r - 0.5) * _Grain;

                return float4(saturate(c), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
