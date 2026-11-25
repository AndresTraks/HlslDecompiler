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
	int4 r0;
	int4 r1;
	int4 r2;
	r0 = i[sv_groupindex.x];
	r1.x = sv_groupindex.x + 64;
	r1 = i[r1.x].wzyx;
	r0.y = ((uint)r0.y >= 4) ? -1 : 0;
	if (r0.y != 0) {
		r0.x = r0.x & 3;
		r0.y = (r0.z == 2) ? -1 : 0;
		if (r0.y != 0) {
			r2.x = 64 + -(icb[r0.x].x);
			r2.y = r0.w * icb[r0.x].x;
			r2.x = r2.x * r1.x + r2.y;
			r2.x = r2.x + 32;
			r2.x = (uint)r2.x >> 6;
		}
		if (r0.y == 0) {
			r0.y = (r0.z == 3) ? -1 : 0;
			if (r0.y != 0) {
				r0.z = 64 + -(icb[r0.x].y);
				r2.y = r0.w * icb[r0.x].y;
				r0.z = r0.z * r1.x + r2.y;
				r0.z = r0.z + 32;
				r2.x = (uint)r0.z >> 6;
			}
			if (r0.y == 0) {
				r0.y = 64 + -(icb[r0.x].z);
				r0.x = r0.w * icb[r0.x].z;
				r0.x = r0.y * r1.x + r0.x;
				r0.x = r0.x + 32;
				r1.x = (uint)r0.x >> 6;
			} else {
				r1.x = r2.x;
			}
		} else {
			r1.x = r2.x;
		}
	} else {
		r1.x = 255;
	}
	r0.x = r1.w & 3;
	r0.xyz = (r0.xxx == int3(1, 2, 3)) ? -1 : 0;
	r2.zw = (r0.zz != 0) ? r1.xy : r1.yx;
	r2.xy = r1.wz;
	r2.yzw = (r0.yyy != 0) ? r1.xyz : r2.yzw;
	r0 = (r0.x != 0) ? r1.xzyw : r2;
	r0.yzw = r0.yzw << int3(8, 16, 24);
	r0.x = r0.y | r0.x;
	r0.x = r0.z | r0.x;
	r0.x = r0.w | r0.x;
	o[sv_groupindex.x] = r0.x;
}
