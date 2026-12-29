// Constant pixel-width ribbon. NORMAL = tangent, uv.x = side (-1/1), uv.y = position along the orbit (0..1).
Shader "SolarSystem/OrbitLine"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Head ("Planet position 0..1", Float) = 0
        _Width ("Width in px", Float) = 1.6
        _Direction ("Travel direction", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float _Head, _Width, _Direction;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                float3 p = UnityObjectToViewPos(v.vertex);
                float3 t = mul((float3x3)UNITY_MATRIX_MV, v.normal);
                float px = 2 / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                p += normalize(cross(p, t) + 1e-9) * v.texcoord.x * (_Width * 0.5 + 0.5) * px * abs(p.z);
                o.pos = mul(UNITY_MATRIX_P, float4(p, 1));
                o.uv = v.texcoord.xy;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float behind = frac((_Head - i.uv.y) * _Direction); // 0 right behind the planet
                float a = lerp(0.9, 0.16, pow(behind, 0.6));
                a *= saturate((1 - abs(i.uv.x)) * 2.5);
                return fixed4(_Color.rgb, _Color.a * a);
            }
            ENDCG
        }
    }
}
