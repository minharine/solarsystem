Shader "SolarSystem/Sun"
{
    Properties { _MainTex ("Surface", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 wp:TEXCOORD1; float3 n:TEXCOORD2; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                // Two layers drifting against each other make the surface churn.
                float3 a = tex2D(_MainTex, i.uv + float2(_Time.x * 0.05, 0)).rgb;
                float3 b = tex2D(_MainTex, i.uv * float2(2, 1) - float2(_Time.x * 0.08, 0)).rgb;
                float ndv = saturate(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.wp)));
                float3 col = (a * 0.75 + a * b * 0.9) * lerp(0.75, 1.35, ndv);
                col += float3(1, 0.45, 0.1) * pow(1 - ndv, 2) * 0.6;
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
