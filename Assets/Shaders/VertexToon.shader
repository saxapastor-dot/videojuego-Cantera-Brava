Shader "Cantera/VertexToon"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            fixed4 _Color;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float3 n:TEXCOORD0; float3 wp:TEXCOORD1; SHADOW_COORDS(2) UNITY_FOG_COORDS(3) };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color * _Color;
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            // El alfa del color de vértice es el brillo: 1 mate, menor reluciente
            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float ndl = dot(n, _WorldSpaceLightPos0.xyz);
                float band = smoothstep(-0.15, 0.35, ndl) * 0.7 + smoothstep(0.5, 0.75, ndl) * 0.3;
                float sh = SHADOW_ATTENUATION(i);
                float3 light = ShadeSH9(float4(n,1)) * 1.05 + _LightColor0.rgb * band * sh * 0.68;
                float3 view = normalize(_WorldSpaceCameraPos - i.wp);
                float gloss = saturate(1.0 - i.color.a);
                float spec = pow(saturate(dot(n, normalize(view + _WorldSpaceLightPos0.xyz))), 40.0) * gloss * sh * 0.8;
                float rim = pow(1.0 - saturate(dot(n, view)), 4.0) * gloss * 0.25;
                fixed4 c = fixed4(i.color.rgb * light + _LightColor0.rgb * spec + rim, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata_base v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            fixed4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
