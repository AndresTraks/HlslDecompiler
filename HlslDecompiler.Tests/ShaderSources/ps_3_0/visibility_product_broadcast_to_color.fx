float4 lights[4] : register(c0);
sampler2D tex : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 1;
	[unroll]
	for (int i = 0; i < 4; i++) {
		t0 *= saturate(1 - tex2D(tex, texcoord + lights[i].xy).w * lights[i].w);
	}
	return t0;
}
