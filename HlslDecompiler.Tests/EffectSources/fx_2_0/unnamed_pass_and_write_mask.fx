// A pass without a name, its shaders named for the technique alone, and a
// colour write mask, written as the flags it sets. The fog divisor is a
// preshader, as every fx_2_0 effect here has one to check.
float4x4 worldViewProj;
float4 color : DIFFUSE = float4(1, 0, 0, 1);
shared float fogStart = 10, fogEnd = 100;
float4 vsCommon(float4 pos : POSITION, out float fog : FOG) : POSITION
{
    float4 p = mul(pos, worldViewProj);
    fog = saturate((fogEnd - p.z) / (fogEnd - fogStart));
    return p;
}
float4 psFlat() : COLOR { return color; }
float4 psHalf() : COLOR { return color * 0.5; }
technique Hi { pass { VertexShader = compile vs_2_0 vsCommon(); PixelShader = compile ps_2_0 psFlat(); FogEnable = true; ColorWriteEnable = Red | Green | Alpha; } }
technique Lo < bool fallback = true; >
{
    pass First { VertexShader = compile vs_1_1 vsCommon(); PixelShader = compile ps_2_0 psHalf(); }
    pass Second { VertexShader = compile vs_1_1 vsCommon(); PixelShader = NULL; Lighting = false; }
}
