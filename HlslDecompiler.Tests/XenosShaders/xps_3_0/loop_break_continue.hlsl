int n : register(i0);
float4 k[8];

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	float4 t1 = 0;
	[loop]
	for (int i = 0; i < n; i++) {
		if (k[i].w >= 0) {
			t0 = t0 + texcoord * k[i];
			float t2 = (10 < t0.x) ? 1 : 0;
			if (t2 != 0) {
				break;
			}
		}
		t1 = t0.wzyx;
	}
	return t1.wzyx;
}
