float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float3 t0 = texcoord.xyw;
	float t1 = 0;
	float t2 = step(0, t0.y) * step(0, texcoord.z);
	float t3 = t2 == 0 ? 0 : 1.0;
	float t4 = 0;
	float t5 = t2 == 0 ? t0.x : t0.x + 1;
	float t6 = 0;
	if (t3 != 0) {
		t6 = texcoord.z;
	}
	[loop]
	for (int i = 0; i < 255 && t3 != 0; i++) {
		float t7 = t2 == 0 ? 0 : 1.0;
		if (t3 != 0) {
			if (t7 != 0) {
				t5 -= 0.5;
				t2 = t5 > 0 ? 1 : 0;
				t4 += t6 * dot(float3(0.75, 0.25, 0.5), t0.zxy);
				t6++;
				t0 += float3(0.25, 0.5, 0.75);
			}
			t1 = t2 == 0 ? 0 : 1.0;
		}
		if (t3 != 0) {
			t3 = t1;
		}
	}
	[branch]
	if (texcoord.z >= 0) {
		t5 = 0.5;
	}
	return t4 + t5;
}
