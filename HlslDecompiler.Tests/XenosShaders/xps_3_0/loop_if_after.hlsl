float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = texcoord.x;
	float t1 = texcoord.y;
	float t2 = texcoord.w;
	float t3 = 0;
	float t4 = step(0, t1) * step(0, texcoord.z);
	float t5 = abs(t0) >= 0 ? 0 : 1;
	float t6 = t4 == 0 ? 0 : 1.0;
	float t7 = t4 == 0 ? t0 : t0 + 1;
	float t8 = 0;
	if (t6 != 0) {
		t8 = texcoord.z;
	}
	[loop]
	for (int i = 0; i < 255 && t6 != 0; i++) {
		float t9 = t4 == 0 ? 0 : 1.0;
		if (t6 != 0) {
			if (t9 != 0) {
				t7 = t7 - 0.5;
				t4 = -t7 >= 0 ? 0 : 1;
				t5 = t5 + t8 * dot(float3(0.75, 0.25, 0.5), float3(t2, t0, t1));
				t8 = t8 + 1;
				t0 = t0 + 0.25;
				t1 = t1 + 0.5;
				t2 = t2 + 0.75;
			}
			t3 = t4 == 0 ? 0 : 1.0;
		}
		if (t6 != 0) {
			t6 = t3;
		}
	}
	[branch]
	if (texcoord.z >= 0) {
		t7 = 0.5;
	}
	return t5 + t7;
}
