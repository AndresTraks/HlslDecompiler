float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0;
	float t1 = texcoord.x;
	float t2 = texcoord.y;
	float t3 = texcoord.w;
	float t4 = 0;
	float t5 = step(0, t2) * step(0, texcoord.z);
	float t6 = abs(t1) >= 0 ? 0 : 1;
	float t7 = t5 == 0 ? t1 : t1 + 1;
	float t8 = t5 == 0 ? 0 : 1.0;
	if (t8 != 0) {
		t0 = texcoord.z;
	}
	[loop]
	for (int i = 0; i < 255 && t8 != 0; i++) {
		float t9 = t5 == 0 ? 0 : 1.0;
		if (t8 != 0) {
			if (t9 != 0) {
				t7 = t7 - 0.5;
				t5 = -t7 >= 0 ? 0 : 1;
				t6 = t6 + t0 * dot(float3(0.75, 0.25, 0.5), float3(t3, t1, t2));
				t0 = t0 + 1;
				t1 = t1 + 0.25;
				t2 = t2 + 0.5;
				t3 = t3 + 0.75;
			}
			t4 = t5 == 0 ? 0 : 1.0;
		}
		if (t8 != 0) {
			t8 = t4;
		}
	}
	return t6 + (texcoord.z >= 0 ? 0.5 : t7);
}
