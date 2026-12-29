// Camera-facing additive glow. Quad corners are -1..1; the sun's edge sits at 1/_Extent.
Shader "SolarSystem/Corona"
{
    Properties { _Color ("Color", Color) = (1,0.6,0.25,1) _Extent ("Extent in radii", Float) = 6 }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float _Extent;
            struct v2f { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                float scale = length(unity_ObjectToWorld._m00_m10_m20) * _Extent;
                float4 c = mul(UNITY_MATRIX_MV, float4(0, 0, 0, 1));
                c.xy += v.vertex.xy * scale;
                o.pos = mul(UNITY_MATRIX_P, c);
                o.p = v.vertex.xy;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float r = length(i.p) * _Extent;
                float ang = atan2(i.p.y, i.p.x);
                float rays = 1 + 0.10 * sin(ang * 7 + _Time.y * 0.15) + 0.07 * sin(ang * 13 - _Time.y * 0.22);
                float fade = saturate(1 - length(i.p));
                float glow = pow(1 / max(r, 1), 2.2) * rays * fade * fade * 1.5;
                return fixed4(_Color.rgb * glow, 1);
            }
            ENDCG
        }
    }
}
