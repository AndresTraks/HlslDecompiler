float4 steps[8];
sampler2D s0;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0;
	float4 t1 = 0;
	[loop]
	for (int i = 0; i < 8; i++) {
		float2 t2 = float2(steps[t0].z, t0 + 1);
		if (t2.x >= 0) {
			t2.x = t2.x >= 0 ? t0 : t2.y;
			t1 += tex2Dlod(s0, float4(texcoord + steps[t2.x].xy, 0, 0)) * steps[t2.x].z;
		}
		t0 = t2.y;
	}
	return t1;
}
