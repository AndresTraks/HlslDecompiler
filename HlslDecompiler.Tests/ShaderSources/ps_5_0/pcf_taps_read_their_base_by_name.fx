cbuffer C : register(b0)
{
	float4x4 lvp;
	float bias;
	float2 texel;
};

SamplerComparisonState cmp;
Texture2D<float> sm;

float main(float3 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = mul(float4(texcoord, 1), lvp);
	float3 t1 = t0.xyz / t0.w;
	float2 t2 = float2(0.5, -0.5) * t1.xy + 0.5;
	float t3 = t1.z - bias;
	float t4 = sm.SampleCmpLevelZero(cmp, t2 + float2(1, 0) * texel.xy, t3).x;
	float t5 = sm.SampleCmpLevelZero(cmp, t2 + float2(0, 1) * texel.xy, t3).x;
	float t6 = sm.SampleCmpLevelZero(cmp, t2 + texel, t3).x;
	float t7 = sm.SampleCmpLevelZero(cmp, t2, t3).x;
	return 0.25 * (t4 + t7 + t5 + t6);
}
