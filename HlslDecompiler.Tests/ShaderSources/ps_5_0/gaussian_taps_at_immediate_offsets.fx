SamplerState lin;
Texture2D tex;

static const float weights[3] =
{
	0.4, 0.24, 0.06
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int i = -2; i < 3; i++) {
		t0 += weights[abs(i)] * tex.Sample(lin, texcoord, int2(i, 0));
	}
	return t0;
}
