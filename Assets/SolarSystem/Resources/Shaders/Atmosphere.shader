// Thin additive halo around a planet. Sphere of radius _Shell around a planet of radius 1.
Shader "SolarSystem/Atmosphere"
{
    Properties { _Color ("Color", Color) = (0.4,0.7,1,1) _Shell ("Shell scale", Float) = 1.06 }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float _Shell;
            struct v2f { float4 pos:SV_POSITION; float3 wp:TEXCOORD0; float3 n:TEXCOORD1; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 l = normalize(-unity_ObjectToWorld._m03_m13_m23);
                float ndv = saturate(dot(n, normalize(_WorldSpaceCameraPos - i.wp)));
                float edge = sqrt(1 - 1 / (_Shell * _Shell)); // where the planet's own limb appears
                float glow = ndv < edge ? pow(ndv / edge, 2.5) : exp(-(ndv - edge) * 6);
                return fixed4(_Color.rgb * _Color.a * glow * smoothstep(-0.3, 0.5, dot(n, l)), 1);
            }
            ENDCG
        }
    }
}
