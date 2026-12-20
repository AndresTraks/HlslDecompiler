StructuredBuffer<uint4> i : register(t0);
RWStructuredBuffer<uint4> o : register(u0);

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	uint2 t0;
	if ((sv_groupindex & 15) < 12) {
		t0 = uint2(i[sv_groupindex].x, 4);
	} else {
		t0.x = 0;
		for (uint t1 = 0; t1 < 16; t1 = t1 + 1) {
			uint4 t2 = i[t1 + sv_groupindex + 64];
			t0.x = t0.x + dot(t2, t2);
		}
		t0.y = 6;
	}
	o[sv_groupindex] = uint4(t0, 0, 0);
}
