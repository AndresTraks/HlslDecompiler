float2 texel;
sampler2D shadow;

float4 main(float3 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0;
	[unroll]
	for (int i = 0; i < 4; i++) {
		[unroll]
		for (int j = 0; j < 4; j++) {
			float t1 = tex2D(shadow, (float2(j, i) - 1.5) * texel + texcoord.xy).x;
			t0 += texcoord.z >= t1 ? 0 : 1;
		}
	}
	return 0.0625 * t0;
}
