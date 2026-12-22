cbuffer C : register(b0)
{
	float2 texel;
};

SamplerComparisonState cmp;
Texture2D<float> shadowMap;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = shadowMap.SampleCmpLevelZero(cmp, i.texcoord.xy + float2(-1, 0) * texel.xy, i.texcoord.z).x;
	float t1 = shadowMap.SampleCmpLevelZero(cmp, i.texcoord.xy + float2(-1, 1) * texel.xy, i.texcoord.z).x;
	float t2 = shadowMap.SampleCmpLevelZero(cmp, i.texcoord.xy + float2(0, -1) * texel.xy, i.texcoord.z).x;
	float t3 = shadowMap.SampleCmpLevelZero(cmp, i.texcoord.xy + float2(0, 1) * texel.xy, i.texcoord.z).x;
	float t4 = shadowMap.SampleCmpLevelZero(cmp, i.texcoord.xy + float2(1, -1) * texel.xy, i.texcoord.z).x;
	float t5 = shadowMap.SampleCmpLevelZero(cmp, i.texcoord.xy + float2(1, 0) * texel.xy, i.texcoord.z).x;
	float t6 = shadowMap.SampleCmpLevelZero(cmp, i.texcoord.xy + texel, i.texcoord.z).x;
	float t7 = shadowMap.SampleCmpLevelZero(cmp, i.texcoord.xy - texel, i.texcoord.z).x;
	float t8 = shadowMap.SampleCmpLevelZero(cmp, i.texcoord.xy, i.texcoord.z).x;
	float t9 = t2 + t7 + t4 + t0 + t8 + t5 + t1 + t3 + t6;
	return 0.111111112 * t9;
}
