float4 offsets[8] : register(c0);
sampler2D tex : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	for (int i = 0; i < 8; i++) {
		float4 t1 = tex2D(tex, texcoord + offsets[i].xy);
		t0 += t1 * offsets[i].z;
	}
	return t0;
}
