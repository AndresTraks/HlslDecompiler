cbuffer cb : register(b0)
{
	float2 texel;
};

SamplerState s;
Texture2D tex;

static const float weights[5] =
{
	0.05, 0.4, 0.3, 0.15, 0.1
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int i = -1; i < 4; i++) {
		t0 += weights[i + 1] * tex.Sample(s, float2(i, 0) * texel + texcoord);
	}
	return t0;
}
