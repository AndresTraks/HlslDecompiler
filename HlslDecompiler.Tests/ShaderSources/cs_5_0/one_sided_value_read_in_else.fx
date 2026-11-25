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
	uint3 t0 = i[sv_groupindex].xzw;
	uint t1 = i[sv_groupindex + 64].w;
	int t2 = 0;
	uint3 t3 = i[sv_groupindex + 64].zyx;
	if (i[sv_groupindex].y >= 4) {
		t0.x = t0.x & 3;
		if (t0.y == 2) {
			t2 = (64 - icb[t0.x].x) * t1 + t0.z * icb[t0.x].x + 32 >> 6;
		}
		if (t0.y != 2) {
			if (t0.y == 3) {
				t2 = (64 - icb[t0.x].y) * t1 + t0.z * icb[t0.x].y + 32 >> 6;
			}
			if (t0.y != 3) {
				t1 = (64 - icb[t0.x].z) * t1 + t0.z * icb[t0.x].z + 32 >> 6;
			} else {
				t1 = t2;
			}
		} else {
			t1 = t2;
		}
	} else {
		t1 = 255;
	}
	int t4 = t3.z & 3;
	o[sv_groupindex] = ((((t4 == 1 ? t3.y : t4 == 2 ? t1 : t3.y) * 256) | (t4 == 1 ? t1 : t3.z)) | ((t4 == 1 ? t3.x : t4 == 2 ? t3.x : t4 == 3 ? t1 : t3.x) * 65536)) | ((t4 == 1 ? t3.z : t4 == 2 ? t3.y : t4 == 3 ? t3.x : t1) * 16777216);
}
