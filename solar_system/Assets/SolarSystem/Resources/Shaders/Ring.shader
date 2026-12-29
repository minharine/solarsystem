// Planet ring. uv.x runs from the inner to the outer edge; the planet has radius 1.
Shader "SolarSystem/Ring"
{
    Properties { _MainTex ("Ring", 2D) = "white" {} _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Tint;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 wp:TEXCOORD1; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, float2(clamp(i.uv.x, 0.002, 0.998), 0.5)) * _Tint;
                float3 c = unity_ObjectToWorld._m03_m13_m23;
                float radius = length(unity_ObjectToWorld._m00_m10_m20);
                float3 l = normalize(-c);
                float3 d = i.wp - c;
                float along = dot(d, l);
                float off = length(d - along * l) / radius;
                float lit = along < 0 ? smoothstep(0.97, 1.03, off) : 1;
                col.rgb *= lerp(0.04, 1.1, lit);
                return col;
            }
            ENDCG
        }
    }
}
