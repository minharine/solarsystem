// Asteroid and Kuiper belts, animated on the GPU.
// uv0 = quad corner, uv1 = (semi-major axis AU, start angle), uv2 = (height AU, size)
Shader "SolarSystem/Belt"
{
    Properties { _Color ("Color", Color) = (0.7,0.65,0.6,1) _Days ("Days", Float) = 0 _Blend ("Real scale", Float) = 0 _Map ("Map", Vector) = (17,0.55,8,0) }
    SubShader
    {
        Tags { "Queue"="Transparent-8" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float _Days, _Blend; float4 _Map;
            struct appdata { float4 vertex:POSITION; float2 uv0:TEXCOORD0; float2 uv1:TEXCOORD1; float2 uv2:TEXCOORD2; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float a:TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o;
                float au = v.uv1.x;
                float ang = v.uv1.y + _Days * 6.2831853 / (365.25 * pow(au, 1.5));
                float r = lerp(_Map.x * pow(au, _Map.y), _Map.z * au, _Blend);
                float3 p = float3(cos(ang), v.uv2.x / au, sin(ang)) * r;
                float3 vp = mul(UNITY_MATRIX_V, float4(p, 1)).xyz;
                float px = 2 / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y) * abs(vp.z);
                float natural = v.uv2.y * lerp(0.026, 0.012, _Blend);
                float size = max(natural, px * 0.9);
                vp.xy += v.uv0 * size;
                o.pos = mul(UNITY_MATRIX_P, float4(vp, 1));
                o.uv = v.uv0;
                o.a = saturate(0.3 + v.uv2.y * 0.6) * lerp(0.3, 1, saturate(natural / size)); // sub-pixel rocks fade instead of piling up
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                return fixed4(_Color.rgb, _Color.a * i.a * saturate((1 - length(i.uv)) * 3));
            }
            ENDCG
        }
    }
}
