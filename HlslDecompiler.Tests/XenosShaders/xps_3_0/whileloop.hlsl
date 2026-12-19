float4 k;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float3 t0 = texcoord.yzw;
	float t1 = texcoord.x;
	float t2 = 0;
	float t3 = (t1 < k.x) ? 1 : 0;
	[loop]
	for (int i = 0; i < 16 && t3 != 0; i++) {
		if (t3 != 0) {
			t0 = 1.5 * t0 + 0.100000001;
			t1 = 1.5 * t1 + 0.100000001;
			t2 = (t1 < k.x) ? 1 : 0;
		}
		if (t3 != 0) {
			t3 = t2;
		}
	}
	return float4(t1, t0);
}
