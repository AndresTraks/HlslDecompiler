struct PS_IN
{
	float4 texcoord : TEXCOORD;
	nointerpolation uint idx : IDX;
};

float4 main(PS_IN i) : SV_Target
{
	uint2 t0 = uint2(i.idx & 3, (i.idx >> 2) & 3);
	float4 t1 = 0;
	for (uint t2 = 0; t2 < t0.x; t2++) {
		for (uint t3 = 0; t3 < t0.y; t3++) {
			if (t2 == t3) {
				break;
			}
			t1 += i.texcoord * (float)(t2 + t3);
		}
		t1.w++;
	}
	return t1;
}
