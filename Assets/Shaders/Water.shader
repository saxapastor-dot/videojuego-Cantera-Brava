Shader "Cantera/Water"
{
    Properties { _Color ("Deep", Color) = (0.08,0.28,0.55,0.82) _Foam ("Foam", Color) = (0.75,0.92,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Color, _Foam;
            struct v2f { float4 pos:SV_POSITION; float3 wp:TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert(appdata_base v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                v.vertex.y += sin(w.x * 0.9 + _Time.y * 2.0) * 0.06 + cos(w.z * 0.7 + _Time.y * 1.4) * 0.05;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wp = w;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float s = sin(i.wp.x * 2.1 + sin(i.wp.z * 1.3) * 2.0 - _Time.y * 2.5) * sin(i.wp.z * 0.9 + i.wp.x * 0.3);
                fixed4 c = lerp(_Color, _Foam, smoothstep(0.86, 0.95, s) * 0.7);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
