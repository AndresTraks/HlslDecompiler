cbuffer L : register(b0)
{
	float3 lightPos;
	float lightRange;
	float3 lightColor;
	float bias;
};

SamplerComparisonState cmp;
SamplerState lin;
TextureCube<float> shadowCube;
Texture2D diffuseTex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 texcoord : TEXCOORD;
	float3 normal : NORMAL;
	float2 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = lightPos - i.texcoord;
	float t1 = length(t0);
	float3 t2 = t0 / t1;
	float t3 = saturate(dot(normalize(i.normal), t2));
	float t4 = t1 / lightRange;
	float t5 = 1 - saturate(t4);
	float t6 = t5 * t5;
	float3 t7 = diffuseTex.Sample(lin, i.texcoord1).xyz;
	float t8 = shadowCube.SampleCmpLevelZero(cmp, -t2, t4 - bias).x;
	return float4(t7 * lightColor * t3 * t8 * t6, 1);
}
