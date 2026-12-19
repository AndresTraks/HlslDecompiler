float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = texcoord.x;
	float t1 = texcoord.y;
	float t5 = texcoord.w;
	float t6 = 0;
	float t2 = abs(t0) >= 0 ? 0 : 1;
	float t4 = t0 + 1;
	float t3 = step(0, t1) * step(0, texcoord.z);
	float2 t7 = float2(t2, 0);
	float t8 = t3 == 0 ? 0.0 : 1.0;
	float2 t9 = float2(t3 == 0 ? t0 : t4, 0);
	float t10 = 0;
	if (t8 != 0) {
		t2 = texcoord.z;
		t10 = t2;
	}
	[loop]
	for (int i = 0; i < 255 && t8 != 0; i++) {
		float t11 = t3 == 0 ? 0.0 : 1.0;
		if (t8 != 0) {
			if (t11 != 0) {
				t9 = float2(t9.x - 0.5, t10);
				t10 = t9.y + 1;
				t2 = -t9.x >= 0 ? 0 : 1;
				t3 = t2;
				t7.y = t5;
				t4 = dot(float3(0.75, 0.25, 0.5), float3(t7.y, t0, t1));
				t7.x = t7.x + t4 * t9.y;
				t0 = t0 + 0.25;
				t1 = t1 + 0.5;
				t5 = t7.y + 0.75;
			}
			t6 = t3 == 0 ? 0.0 : 1.0;
		}
		if (t8 != 0) {
			t8 = t6;
		}
	}
	[branch]
	if (texcoord.z >= 0) {
		t9.x = 0.5;
	}
	return t7.x + t9.x;
}
