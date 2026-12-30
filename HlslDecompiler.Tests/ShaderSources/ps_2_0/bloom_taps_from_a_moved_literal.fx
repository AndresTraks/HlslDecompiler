float2 texel;
float threshold;
sampler2D hdr;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[unroll]
	for (int i = 0; i < 2; i++) {
		[unroll]
		for (int j = 0; j < 2; j++) {
			t0 += max(tex2D(hdr, (2 * float2(j, i) - 0.5) * texel + texcoord) - threshold, 0);
		}
	}
	return 0.25 * t0;
}
