cbuffer cb : register(b0)
{
	float4x4 lightViewProj;
	float bias;
};

SamplerComparisonState cmp;
Texture2D<float> shadow;

float main(float3 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = mul(float4(texcoord, 1), lightViewProj);
	float2 t1 = float2(0.5, -0.5) * (t0.xy / t0.w) + 0.5;
	float t2 = t0.z / t0.w - bias;
	float t3 = 0;
	[unroll]
	for (int i = -1; i < 2; i++) {
		[unroll]
		for (int j = -1; j < 2; j++) {
			t3 += shadow.SampleCmpLevelZero(cmp, t1, t2, int2(j, i));
		}
	}
	return 0.111111112 * t3;
}
