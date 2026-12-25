float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0;
	float3 t1 = texcoord.xyw;
	float t2 = 0;
	float t3 = step(0, t1.y) * step(0, texcoord.z);
	float t4 = t3 == 0 ? t1.x : t1.x + 1;
	float t5 = t3 == 0 ? 0 : 1.0;
	float t6 = 0;
	if (t5 != 0) {
		t0 = texcoord.z;
	}
	[loop]
	for (int i = 0; i < 255 && t5 != 0; i++) {
		float t7 = t3 == 0 ? 0 : 1.0;
		if (t5 != 0) {
			if (t7 != 0) {
				t4 -= 0.5;
				t3 = t4 > 0 ? 1 : 0;
				t6 += t0 * dot(float3(0.75, 0.25, 0.5), t1.zxy);
				t0++;
				t1 += float3(0.25, 0.5, 0.75);
			}
			t2 = t3 == 0 ? 0 : 1.0;
		}
		if (t5 != 0) {
			t5 = t2;
		}
	}
	return t6 + (texcoord.z >= 0 ? 0.5 : t4);
}
