float weights[9];
float2 texel;
sampler2D scene : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[unroll]
	for (int i = -1; i < 2; i++) {
		[unroll]
		for (int j = -1; j < 2; j++) {
			t0 += tex2D(scene, float2(j, i) * texel + texcoord) * weights[3 * i + j + 4];
		}
	}
	return t0;
}
