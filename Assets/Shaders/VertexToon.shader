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
            float hash(float3 p) { return frac(sin(dot(p, float3(12.9898,78.233,37.719))) * 43758.5453); }
            fixed4 frag(v2f i) : SV_Target
            {
                float ndl = dot(normalize(i.n), _WorldSpaceLightPos0.xyz);
                float band = smoothstep(-0.05, 0.1, ndl) * 0.65 + smoothstep(0.55, 0.65, ndl) * 0.35;
                float sh = SHADOW_ATTENUATION(i);
                float3 light = ShadeSH9(float4(normalize(i.n),1)) + _LightColor0.rgb * band * sh;
                float grain = 0.96 + 0.08 * hash(floor(i.wp * 3.0));
                fixed4 c = fixed4(i.color.rgb * light * grain, 1);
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
