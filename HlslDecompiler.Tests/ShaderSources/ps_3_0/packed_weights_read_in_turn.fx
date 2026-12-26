float4 offsets[8];
float4 weights[2];
sampler2D s;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[unroll]
	for (int i = 0; i < 8; i++) {
		t0 += tex2D(s, texcoord + offsets[i].xy) * weights[i / 4][i % 4];
	}
	return t0;
}
