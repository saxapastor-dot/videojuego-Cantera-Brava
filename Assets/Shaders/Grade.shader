Shader "Hidden/Cantera/Grade"
{
    Properties { _MainTex ("", 2D) = "white" {} }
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
            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed3 c = tex2D(_MainTex, i.uv).rgb;
                float g = dot(c, fixed3(0.3, 0.59, 0.11));
                c = lerp(g.xxx, c, 1.15);
                c = (c - 0.5) * 1.06 + 0.5;
                c *= fixed3(1.04, 1.0, 0.95);
                float2 d = i.uv - 0.5;
                c *= 1.0 - dot(d, d) * 0.45;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
