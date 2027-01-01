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
                c = lerp(g.xxx, c, 1.08);
                c = (c - 0.5) * 1.03 + 0.5;
                c *= fixed3(1.02, 1.0, 0.97);
                float2 d = i.uv - 0.5;
                c *= 1.0 - dot(d, d) * 0.3;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
