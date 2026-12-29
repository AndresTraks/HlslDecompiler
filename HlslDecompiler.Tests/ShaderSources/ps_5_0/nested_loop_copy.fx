struct PS_IN
{
	float4 texcoord : TEXCOORD;
	nointerpolation uint idx : IDX;
};

float4 main(PS_IN i) : SV_Target
{
	uint2 t0 = uint2(i.idx & 3, (i.idx >> 2) & 3);
	float4 t1 = 0;
	for (uint j = 0; j < t0.x; j++) {
		for (uint k = 0; k < t0.y; k++) {
			if (j == k) {
				break;
			}
			t1 += i.texcoord * (float)(j + k);
		}
		t1.w++;
	}
	return t1;
}
