cbuffer cb : register(b0)
{
	float4 kernel[9];
};

SamplerComparisonState cmp;
Texture2D<float> shadow;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

float main(PS_IN i) : SV_Target
{
	float t0 = 0;
	[unroll]
	for (int j = -1; j < 2; j++) {
		[unroll]
		for (int k = -1; k < 2; k++) {
			float t1 = shadow.SampleCmpLevelZero(cmp, i.texcoord, i.texcoord1, int2(k, j));
			t0 += t1 * kernel[3 * j + k + 4].x;
		}
	}
	return t0;
}
