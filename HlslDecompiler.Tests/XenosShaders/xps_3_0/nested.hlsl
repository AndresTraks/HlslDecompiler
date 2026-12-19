int n : register(i0);
int m : register(i1);
float4 k;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = abs(texcoord.x) >= 0 ? 0 : 1;
	float4 t1 = 0;
	float4 t2 = 0;
	[loop]
	for (int i = 0; i < n; i++) {
		float t3 = abs(texcoord.x) >= 0 ? 0 : 1;
		[loop]
		for (int j = 0; j < m; j++) {
			t1 = texcoord.wzyx * k.wzyx;
			t2 = t2 + t1.wzyx * (t0 + t3);
			t3 = t3 + 1;
		}
		t0 = t0 + 1;
		t1 = t2.wzyx;
	}
	return t1.wzyx;
}
