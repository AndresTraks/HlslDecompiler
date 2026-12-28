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
	for (int j = -1; j < 2; j++) {
		[unroll]
		for (int k = -1; k < 2; k++) {
			t0 += shadowMap.SampleCmpLevelZero(cmp, float2(k, j) * texel + i.texcoord.xy, i.texcoord.z);
		}
	}
	return 0.111111112 * t0;
}
