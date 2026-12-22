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
	float t0 = 0;
	[unroll]
	for (int i_ = -1; i_ < 2; i_++) {
		[unroll]
		for (int j = -1; j < 2; j++) {
			t0 += shadowMap.SampleCmpLevelZero(cmp, float2(j, i_) * texel + i.texcoord.xy, i.texcoord.z).x;
		}
	}
	return 0.111111112 * t0;
}
