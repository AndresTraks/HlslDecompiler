// The vertex shader reads world only as (float3x3)world, so its constant table
// gives world three registers; the preshader multiplying world, view and proj
// reads all four rows of world. Its fourth row is world's, not an undeclared c8.
float4x4 world; float4x4 view; float4x4 proj;
float3 lightDir = float3(0, -1, 0);
float lightPower = 2;
float4 lightColor = float4(1, 0.9, 0.8, 1);
float time;
struct VS_OUT { float4 pos : POSITION; float3 n : TEXCOORD0; float wave : TEXCOORD1; };
VS_OUT vs(float4 pos : POSITION, float3 n : NORMAL)
{
    VS_OUT o;
    float4x4 wvp = mul(mul(world, view), proj);
    o.pos = mul(pos, wvp);
    o.n = mul(n, (float3x3)world);
    o.wave = sin(time * 3.14159 * 2) * 0.5 + 0.5;
    return o;
}
float4 ps(VS_OUT i) : COLOR
{
    float3 l = normalize(-lightDir);
    float d = saturate(dot(normalize(i.n), l));
    return lightColor * lightPower * 0.5 * d * i.wave;
}
technique Lit { pass P0 { VertexShader = compile vs_2_0 vs(); PixelShader = compile ps_2_0 ps(); } }
