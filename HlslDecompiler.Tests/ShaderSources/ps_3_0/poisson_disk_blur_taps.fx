float2 texel;
sampler2D src;

static const float2 offsets[8] =
{
	float2(-0.94, -0.4),
	float2(0.94, -0.77),
	float2(-0.09, -0.93),
	float2(0.34, 0.29),
	float2(-0.91, 0.46),
	float2(-0.81, -0.88),
	float2(-0.38, 0.28),
	float2(0.97, 0.75)
};

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[unroll]
	for (int i = 0; i < 8; i++) {
		t0 += tex2D(src, offsets[i] * texel + texcoord);
	}
	return 0.125 * t0;
}
