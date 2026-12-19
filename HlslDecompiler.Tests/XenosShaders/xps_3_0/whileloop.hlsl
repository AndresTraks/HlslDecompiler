float4 k;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = texcoord.x;
	float3 t2 = texcoord.yzw;
	float t1 = (t0 < k.x) ? 1 : 0;
	float t3 = t1 == 0 ? 0.0 : 1.0;
	float t4 = 0;
	[loop]
	for (int i = 0; i < 16 && t3 != 0; i++) {
		if (t3 != 0) {
			t0 = 1.5 * t0 + 0.100000001;
			t2 = 1.5 * t2 + 0.100000001;
			float t5 = (t0 < k.x) ? 1 : 0;
			t4 = t5 == 0 ? 0.0 : 1.0;
		}
		if (t3 != 0) {
			t3 = t4;
		}
	}
	return float4(t0, t2);
}
