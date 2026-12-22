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
	float4 t0 = mul(float4(i.position, 1), lightViewProj);
	float3 t1 = t0.xyz / t0.w;
	float2 t2 = float2(0.5, -0.5) * t1.xy + 0.5;
	if (any(t2 < 0) || any(t2 > 1)) return 1;
	float t3 = t1.z - bias;
	float t4 = 0;
	[unroll]
	for (int i_ = -1; i_ < 2; i_++) {
		[unroll]
		for (int j = -1; j < 2; j++) {
			t4 += shadowMap.SampleCmpLevelZero(cmp, float2(j, i_) * shadowTexel + t2, t3).x;
		}
	}
	return 0.111111112 * t4;
}
