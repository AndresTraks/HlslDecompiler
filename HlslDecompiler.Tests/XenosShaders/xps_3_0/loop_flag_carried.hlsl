float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float2 t0 = texcoord.zw;
	float t1 = texcoord.x;
	float t2 = texcoord.y;
	float t3 = step(0, t2);
	float t4 = step(0, t2);
	float t5 = 0;
	float t6 = 0;
	float t7 = 0;
	float t8 = 0;
	[loop]
	for (int i = 0; i < 255 && t3 != 0; i++) {
		float t9 = -t0.x >= 0 ? 0 : 1;
		if (t3 != 0) {
			if (t9 != 0) {
				t0 = t0 + float2(-1, -0.75);
				t1 = t1 + 0.25;
				t2 = t2 + 0.5;
			}
			t4 = -t0.y >= 0 ? 0 : 1;
			t5 = -t0.y >= 0 ? 0 : 1;
		}
		if (t3 != 0) {
			t3 = t5;
		}
	}
	float t10 = t4 == 0 ? 1.0 : 0.0;
	[loop]
	for (int j = 0; j < 255 && t10 != 0; j++) {
		if (t10 != 0) {
			float t11 = (2 < t1) ? 1 : 0;
			float t12 = t11 == 0 ? 0.0 : 1.0;
			if (t12 != 0) {
				t0 = t0 - float2(0.75, 1);
				t1 = t1 - 0.5;
				t2 = t2 - 0.25;
				t4 = -t2 >= 0 ? 0 : 1;
			}
			t6 = t4 == 0 ? 1.0 : 0.0;
		}
		if (t10 != 0) {
			t10 = t6;
		}
	}
	return float4(t1, t2, t0) + t4;
}
