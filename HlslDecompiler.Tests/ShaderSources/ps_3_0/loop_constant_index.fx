float4 steps[16];
float threshold;
sampler2D s0;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	[loop]
	for (int i = 0; i < 16; i++) {
		float4 t2 = tex2Dlod(s0, float4(texcoord + steps[i].xy, 0, 0));
		if (threshold < t2.w) {
			break;
		}
		t0 += t2;
	}
	return t0;
}
