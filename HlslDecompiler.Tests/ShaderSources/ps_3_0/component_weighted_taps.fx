float2 texel;
float4 w;
sampler2D scene : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[unroll]
	for (int i = 0; i < 4; i++) {
		t0 += w[i] * tex2D(scene, i * texel + texcoord);
	}
	return t0;
}
