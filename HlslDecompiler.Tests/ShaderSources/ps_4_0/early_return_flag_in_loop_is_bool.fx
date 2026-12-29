cbuffer C : register(b0)
{
	float4 pal[16];
	int n;
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	bool t0 = false;
	float4 t1 = 0;
	for (int i = 0; i < n; i++) {
		t0 = pal[i].w >= texcoord.x;
		if (pal[i].w >= texcoord.x) {
			t0 = true;
			t1 = pal[i];
			break;
		}
	}
	t1 = t0 ? t1 : float4(1, 0, 1, 1);
	bool t3 = false;
	float4 t4 = 0;
	for (int j = 0; j < n; j++) {
		t3 = pal[j].w >= texcoord.y;
		if (pal[j].w >= texcoord.y) {
			t3 = true;
			t4 = pal[j];
			break;
		}
	}
	return t1 * (t3 ? t4 : float4(1, 0, 1, 1));
}
