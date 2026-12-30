float2 texel;
sampler2D src;

static const float2 offsets[4] =
{
	float2(0.5, 1.5),
	float2(-1.5, 0.5),
	float2(1.5, -0.5),
	float2(-0.5, -1.5)
};

static const float weights[4] =
{
	0.2, 0.1, 0.4, 0.2
};

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[unroll]
	for (int i = 0; i < 4; i++) {
		t0 += weights[i] * tex2D(src, offsets[i] * texel + texcoord);
	}
	return t0 + 0.100000001 * tex2D(src, texcoord);
}
