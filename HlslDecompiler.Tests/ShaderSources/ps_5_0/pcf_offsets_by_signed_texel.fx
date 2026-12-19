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
	float3 t1 = float3(float2(0.5, -0.5) * (mul(float4(i.position, 1), (float4x2)lightViewProj) / t0) + 0.5, dot(float4(i.position, 1), transpose(lightViewProj)[2]) / t0);
	if (any(t1.xy < 0) || any(t1.xy > 1)) return 1;
	float t2 = t1.z - bias;
	float t3 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(-1, 0) * shadowTexel.xy, t2).x;
	float t4 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(-1, 1) * shadowTexel.xy, t2).x;
	float t5 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(0, -1) * shadowTexel.xy, t2).x;
	float t6 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(0, 1) * shadowTexel.xy, t2).x;
	float t7 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(1, -1) * shadowTexel.xy, t2).x;
	float t8 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + float2(1, 0) * shadowTexel.xy, t2).x;
	float t9 = shadowMap.SampleCmpLevelZero(cmp, t1.xy + shadowTexel, t2).x;
	float t10 = shadowMap.SampleCmpLevelZero(cmp, t1.xy - shadowTexel, t2).x;
	float t11 = shadowMap.SampleCmpLevelZero(cmp, t1.xy, t2).x;
	return 0.111111112 * (t5 + t10 + t7 + t3 + t11 + t8 + t4 + t6 + t9);
}
