float4 steps[16];
float threshold;
sampler2D s0;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	for (float t1 = 0; t1 < 16; t1 = t1 + 1) {
		float4 t2 = tex2Dlod(s0, float4(texcoord + steps[t1].xy, 0, 0));
		if (threshold < t2.w) {
			break;
		}
		t0 = t0 + t2;
	}
	return t0;
}
