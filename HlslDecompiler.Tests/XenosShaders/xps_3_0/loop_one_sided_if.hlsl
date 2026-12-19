float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t3 = 0;
	float t1 = texcoord.x;
	float t0 = texcoord.y;
	float t4 = texcoord.w;
	float t5 = 0;
	float t2 = step(0, t0) * step(0, texcoord.z);
	float t6 = abs(t1) >= 0 ? 0 : 1;
	float t7 = t2 == 0 ? t1 : t1 + 1;
	float t8 = t2 == 0 ? 0 : 1.0;
	if (t8 != 0) {
		t3 = texcoord.z;
	}
	[loop]
	for (int i = 0; i < 255 && t8 != 0; i++) {
		float t9 = t2 == 0 ? 0 : 1.0;
		if (t8 != 0) {
			if (t9 != 0) {
				t7 = t7 - 0.5;
				t2 = -t7 >= 0 ? 0 : 1;
				t6 = t6 + t3 * dot(float3(0.75, 0.25, 0.5), float3(t4, t1, t0));
				t3 = t3 + 1;
				t1 = t1 + 0.25;
				t0 = t0 + 0.5;
				t4 = t4 + 0.75;
			}
			t5 = t2 == 0 ? 0 : 1.0;
		}
		if (t8 != 0) {
			t8 = t5;
		}
	}
	return t6 + (texcoord.z >= 0 ? 0.5 : t7);
}
