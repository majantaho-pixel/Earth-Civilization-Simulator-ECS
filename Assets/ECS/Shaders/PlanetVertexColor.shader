Shader "ECS/PlanetVertexColor"
{
    Properties { _SurfaceBrightness ("Surface Brightness", Range(0.4,1.5)) = 1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "PlanetForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _SurfaceBrightness;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionHCS : SV_POSITION; float3 normalWS : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                half diffuse = saturate(dot(normalWS, normalize(mainLight.direction)));
                half3 lighting = SampleSH(normalWS) + mainLight.color * (0.22h + diffuse * 0.78h);
                return half4(input.color.rgb * lighting * _SurfaceBrightness, 1);
            }
            ENDHLSL
        }
    }
    // Built-in render-pipeline fallback. The project includes URP, but this keeps
    // the generated demo visible even before a URP Pipeline Asset is configured.
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Back
            ZWrite On
            CGPROGRAM
            #pragma vertex VertBuiltIn
            #pragma fragment FragBuiltIn
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            float _SurfaceBrightness;
            struct AppDataBuiltIn
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
            };
            struct VaryingsBuiltIn
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
            };
            VaryingsBuiltIn VertBuiltIn(AppDataBuiltIn input)
            {
                VaryingsBuiltIn output;
                output.position = UnityObjectToClipPos(input.vertex);
                float3 normalWS = UnityObjectToWorldNormal(input.normal);
                float diffuse = saturate(dot(normalWS, normalize(_WorldSpaceLightPos0.xyz)));
                float3 lighting = UNITY_LIGHTMODEL_AMBIENT.rgb +
                    _LightColor0.rgb * (0.22 + diffuse * 0.78);
                output.color = input.color * fixed4(lighting * _SurfaceBrightness, 1);
                return output;
            }
            fixed4 FragBuiltIn(VaryingsBuiltIn input) : SV_Target
            {
                return input.color;
            }
            ENDCG
        }
    }

}
