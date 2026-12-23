cbuffer C : register(b0)
{
	float4 pal[16];
	int n;
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	bool t0 = false;
	float4 t1 = 0;
	for (int t2 = 0; t2 < n; t2++) {
		t0 = pal[t2].w >= texcoord.x;
		if (pal[t2].w >= texcoord.x) {
			t0 = true;
			t1 = pal[t2];
			break;
		}
	}
	t1 = t0 ? t1 : float4(1, 0, 1, 1);
	bool t3 = false;
	float4 t4 = 0;
	for (int t5 = 0; t5 < n; t5++) {
		t3 = pal[t5].w >= texcoord.y;
		if (pal[t5].w >= texcoord.y) {
			t3 = true;
			t4 = pal[t5];
			break;
		}
	}
	return t1 * (t3 ? t4 : float4(1, 0, 1, 1));
}
