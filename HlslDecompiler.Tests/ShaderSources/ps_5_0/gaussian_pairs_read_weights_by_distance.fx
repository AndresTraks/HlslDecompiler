cbuffer cb : register(b0)
{
	float2 texel;
};

SamplerState s;
Texture2D tex;

static const float weights[5] =
{
	0.227027, 0.1945946, 0.1216216, 0.054054, 0.016216
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int i = -4; i < 5; i++) {
		t0 += weights[abs(i)] * tex.Sample(s, float2(i, 0) * texel + texcoord);
	}
	return t0;
}
