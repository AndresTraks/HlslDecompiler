float4 offsets[6] : register(c0);
sampler2D tex : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[unroll]
	for (int i = 0; i < 6; i++) {
		t0 += tex2D(tex, texcoord + offsets[i].xy) * offsets[i].w;
	}
	return t0;
}
