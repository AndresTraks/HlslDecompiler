float2 texel;
sampler2D src;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[unroll]
	for (int i = 0; i < 4; i++) {
		t0 += tex2D(src, float2(i - 1.5, 0) * texel + texcoord);
	}
	return 0.25 * t0;
}
