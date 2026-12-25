float weights[5];
float2 texel;
sampler2D scene : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[unroll]
	for (int i = -4; i < 5; i++) {
		t0 += tex2D(scene, float2(i, 0) * texel + texcoord) * weights[abs(i)];
	}
	return t0;
}
