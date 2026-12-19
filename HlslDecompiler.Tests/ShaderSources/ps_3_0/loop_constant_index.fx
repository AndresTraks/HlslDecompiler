float4 steps[16];
float threshold;
sampler2D s0;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0;
	float4 t1 = 0;
	for (int i = 0; i < 16; i++) {
		float4 t2 = tex2Dlod(s0, float4(steps[t0].xy + texcoord, 0, 0));
		if (threshold < t2.w) {
			break;
		}
		t0 = t0 + 1;
		t1 = t1 + t2;
	}
	return t1;
}
