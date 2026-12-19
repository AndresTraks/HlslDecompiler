float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	int t0 = 0;
	float4 t1 = 0;
	while (t0 < 8) {
		if (t0 == 3) {
			t0 = 4;
			continue;
		}
		t0 = t0 + 1;
		t1 = t1 + texcoord;
	}
	return t1;
}
