cbuffer cb : register(b0)
{
	float2 texel;
};

SamplerState s;
Texture2D tex;

static const float weights[9] =
{
	0.0625, 0.125, 0.0625, 0.125, 0.25, 0.125, 0.0625, 0.125, 0.0625
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int i = -1; i < 2; i++) {
		[unroll]
		for (int j = -1; j < 2; j++) {
			t0 += weights[3 * i + j + 4] * tex.Sample(s, float2(j, i) * texel + texcoord);
		}
	}
	return t0;
}
