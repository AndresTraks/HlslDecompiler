struct PS_IN
{
	float4 texcoord : TEXCOORD;
	nointerpolation uint idx : IDX;
};

float4 main(PS_IN i) : SV_Target
{
	uint2 t0 = uint2(i.idx & 3, (i.idx >> 2) & 3);
	float4 t1 = 0;
	for (uint t2 = 0; t2 < t0.x; t2 = t2 + 1) {
		float4 t3 = t1;
		for (uint t4 = 0; t4 < t0.y; t4 = t4 + 1) {
			if (t2 == t4) {
				break;
			}
			t3 = t3 + i.texcoord * (float)(t2 + t4);
		}
		t1 = t3 + float4(0, 0, 0, 1);
	}
	return t1;
}
