static const int4 icb[16] =
{
	int4(0, 0, 0, 0),
	int4(21, 9, 4, 0),
	int4(43, 18, 9, 0),
	int4(64, 27, 13, 0),
	int4(0, 37, 17, 0),
	int4(0, 46, 21, 0),
	int4(0, 55, 26, 0),
	int4(0, 64, 30, 0),
	int4(0, 0, 34, 0),
	int4(0, 0, 38, 0),
	int4(0, 0, 43, 0),
	int4(0, 0, 47, 0),
	int4(0, 0, 51, 0),
	int4(0, 0, 55, 0),
	int4(0, 0, 60, 0),
	int4(0, 0, 64, 0),
};

StructuredBuffer<uint4> i : register(t0);
RWStructuredBuffer<uint> o : register(u0);

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	int2 t0 = int2(i[sv_groupindex].x & 3, i[sv_groupindex].z & 3);
	int3 t1 = i[sv_groupindex + 64].xyz & 255;
	int3 t2 = i[sv_groupindex + 128].xyz & 255;
	uint3 t3;
	if (t0.y == 2) {
		t3 = (uint3)(64 - icb[t0.x].x) * t1 + t2 * icb[t0.x].x + 32 >> 6;
	} else {
		if (t0.y == 3) {
			t3 = (uint3)(64 - icb[t0.x].y) * t1 + t2 * icb[t0.x].y + 32 >> 6;
		} else {
			t3 = (uint3)(64 - icb[t0.x].z) * t1 + t2 * icb[t0.x].z + 32 >> 6;
		}
	}
	o[sv_groupindex] = (t3.x | (t3.y * 256)) | (t3.z * 65536);
}
