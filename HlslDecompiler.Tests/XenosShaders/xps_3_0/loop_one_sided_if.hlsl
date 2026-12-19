float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t5 = 0;
	float t0 = texcoord.x;
	float t1 = texcoord.y;
	float t6 = texcoord.w;
	float t7 = 0;
	float t2 = abs(t0) >= 0 ? 0 : 1;
	float t4 = t0 + 1;
	float t3 = step(0, t1) * step(0, texcoord.z);
	float2 t8 = float2(t2, 0);
	float2 t9 = float2(t3 == 0 ? t0 : t4, 0);
	float t10 = t3 == 0 ? 0.0 : 1.0;
	if (t10 != 0) {
		t2 = texcoord.z;
		t5 = t2;
	}
	[loop]
	for (int i = 0; i < 255 && t10 != 0; i++) {
		float t11 = t3 == 0 ? 0.0 : 1.0;
		if (t10 != 0) {
			if (t11 != 0) {
				t9 = float2(t9.x - 0.5, t5);
				t5 = t9.y + 1;
				t2 = -t9.x >= 0 ? 0 : 1;
				t3 = t2;
				t8.y = t6;
				t4 = dot(float3(0.75, 0.25, 0.5), float3(t8.y, t0, t1));
				t8.x = t8.x + t4 * t9.y;
				t0 = t0 + 0.25;
				t1 = t1 + 0.5;
				t6 = t8.y + 0.75;
			}
			t7 = t3 == 0 ? 0.0 : 1.0;
		}
		if (t10 != 0) {
			t10 = t7;
		}
	}
	return t8.x + (texcoord.z >= 0 ? 0.5 : t9.x);
}
