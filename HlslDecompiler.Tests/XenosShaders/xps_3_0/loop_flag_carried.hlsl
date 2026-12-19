float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t1 = texcoord.x;
	float t0 = texcoord.y;
	float2 t2 = texcoord.zw;
	float2 t3 = float2(step(0, t0), 0);
	float2 t4 = 0;
	float2 t5 = float2(step(0, t0), 0);
	[loop]
	for (int i = 0; i < 255 && t3.x != 0; i++) {
		float t6 = -t2.x >= 0 ? 0 : 1;
		if (t3.x != 0) {
			if (t6 != 0) {
				t0 = t0 + 0.5;
				t1 = t1 + 0.25;
				t2 = t2 + float2(-1, -0.75);
			}
			t3.y = -t2.y >= 0 ? 0 : 1;
			t5.x = -t2.y >= 0 ? 0 : 1;
		}
		if (t3.x != 0) {
			t3.x = t3.y;
		}
	}
	float t7 = t5.x == 0 ? 1.0 : 0.0;
	[loop]
	for (int j = 0; j < 255 && t7 != 0; j++) {
		if (t7 != 0) {
			float t8 = (2 < t1) ? 1 : 0;
			float t9 = t8 == 0 ? 0.0 : 1.0;
			if (t9 != 0) {
				t0 = t0 - 0.25;
				t1 = t1 - 0.5;
				t2 = t2 - float2(0.75, 1);
				t5.x = -t0 >= 0 ? 0 : 1;
			}
			t4.y = t5.x == 0 ? 1.0 : 0.0;
		}
		if (t7 != 0) {
			t7 = t4.y;
		}
	}
	return float4(t1, t0, t2) + t5.x;
}
