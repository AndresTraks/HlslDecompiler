float radius;

SamplerComparisonState cmp;
Texture2D<float> shadowMap;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 texcoord : TEXCOORD;
};

static const float2 offsets[8] =
{
	float2(-0.94, -0.4),
	float2(0.94, -0.77),
	float2(-0.09, -0.93),
	float2(0.34, 0.29),
	float2(-0.91, 0.46),
	float2(-0.81, -0.88),
	float2(-0.38, 0.28),
	float2(0.97, 0.75)
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = 0;
	[unroll]
	for (int j = 0; j < 8; j++) {
		t0 += shadowMap.SampleCmpLevelZero(cmp, offsets[j] * radius + i.texcoord.xy, i.texcoord.z);
	}
	return 0.125 * t0;
}
