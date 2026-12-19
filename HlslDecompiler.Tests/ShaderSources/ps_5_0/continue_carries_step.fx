float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	bool t0 = texcoord.x > 1;
	int t1 = 0;
	float t2 = 0;
	while (t1 < 8) {
		int t3 = t0 ? 8 : t1;
		if (t2 < -100) {
			t1 = t3 + 1;
			continue;
		}
		t1 = t3 + 1;
		t2 = t2 + texcoord.z;
	}
	return t2;
}
