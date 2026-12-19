cbuffer Shadow : register(b0)
{
	float4x4 lightViewProj;
	float2 shadowTexel;
	float bias;
	float pad;
};

SamplerComparisonState cmp;
Texture2D<float> shadowMap;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 position : POSITION;
};

float main(PS_IN i) : SV_Target
{
	float t0 = dot(float4(i.position, 1), transpose(lightViewProj)[3]);
	float2 t1 = float2(0.5, -0.5) * (mul(float4(i.position, 1), (float4x2)lightViewProj) / t0) + 0.5;
	float t2 = dot(float4(i.position, 1), transpose(lightViewProj)[2]) / t0;
	if (any(t1 < 0) || any(t1 > 1)) return 1;
	float t3 = t2 - bias;
	float t4 = shadowMap.SampleCmpLevelZero(cmp, t1 + shadowTexel, t3).x;
	float t5 = shadowMap.SampleCmpLevelZero(cmp, t1 - shadowTexel, t3).x;
	float t6 = shadowMap.SampleCmpLevelZero(cmp, t1, t3).x;
	float t7 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(-1, 0) * shadowTexel.xy, t3).x;
	float t8 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(-1, 1) * shadowTexel.xy, t3).x;
	float t9 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(0, -1) * shadowTexel.xy, t3).x;
	float t10 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(0, 1) * shadowTexel.xy, t3).x;
	float t11 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(1, -1) * shadowTexel.xy, t3).x;
	float t12 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(1, 0) * shadowTexel.xy, t3).x;
	return 0.111111112 * (t5 + t9 + t11 + t7 + t6 + t12 + t8 + t10 + t4);
}
