float texelRadius;
sampler2D shadow;

static const float2 offsets[6] =
{
	float2(-0.6, 0.2),
	float2(0.3, 0.7),
	float2(0.8, -0.1),
	float2(-0.2, -0.9),
	float2(0.1, 0.1),
	float2(-0.7, -0.5)
};

float4 main(float3 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0;
	[unroll]
	for (int i = 0; i < 6; i++) {
		t0 += texcoord.z >= tex2D(shadow, offsets[i] * texelRadius + texcoord.xy).x ? 0 : 1;
	}
	return 0.166666672 * t0;
}
