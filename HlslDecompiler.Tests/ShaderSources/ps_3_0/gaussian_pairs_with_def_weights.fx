float2 texel : register(c0);
sampler2D tex : register(s0);

static const float weights[5] =
{
	0.227027, 0.1945946, 0.1216216, 0.054054, 0.016216
};

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[unroll]
	for (int i = -4; i < 5; i++) {
		t0 += weights[abs(i)] * tex2D(tex, float2(0, i) * texel + texcoord);
	}
	return t0;
}
