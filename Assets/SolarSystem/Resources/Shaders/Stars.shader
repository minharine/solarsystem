// Point stars at infinity. vertex = direction, uv0 = corner, uv1.x = size in px.
Shader "SolarSystem/Stars"
{
    SubShader
    {
        Tags { "Queue"="Transparent-100" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One ZWrite Off ZTest LEqual Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv0:TEXCOORD0; float2 uv1:TEXCOORD1; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            v2f vert (appdata v)
            {
                v2f o;
                float3 vp = mul((float3x3)UNITY_MATRIX_V, v.vertex.xyz) * 100;
                vp.xy += v.uv0 * v.uv1.x * 2 / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y) * abs(vp.z);
                o.pos = mul(UNITY_MATRIX_P, float4(vp, 1));
                // Pin to the far plane: drawn after the skybox but behind every body.
                #if UNITY_REVERSED_Z
                o.pos.z = o.pos.w * 1e-6;
                #else
                o.pos.z = o.pos.w * 0.999999;
                #endif
                o.uv = v.uv0; o.color = v.color;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float f = saturate(1 - length(i.uv));
                return fixed4(i.color.rgb * f * 2.2, 1);
            }
            ENDCG
        }
    }
}
