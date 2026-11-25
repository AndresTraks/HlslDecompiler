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
	int3 r1;
	int3 r2;
	int3 r3;
	int3 r4;
	r0.x = i[sv_groupindex.x].x;
	r0.y = i[sv_groupindex.x].z;
	r0.zw = sv_groupindex.xx + int2(64, 128);
	r1 = i[r0.z].xyz;
	r1 = r1.xyz & int3(255, 255, 255);
	r2 = i[r0.w].xyz;
	r2 = r2.xyz & int3(255, 255, 255);
	r0.xy = r0.xy & int2(3, 3);
	r0.z = (r0.y == 2) ? -1 : 0;
	if (r0.z != 0) {
		r0.w = 64 + -(icb[r0.x].x);
		r3 = r2.xyz * icb[r0.x].xxx;
		r3 = r0.www * r1.xyz + r3.xyz;
		r3 = r3.xyz + int3(32, 32, 32);
		r3 = (uint3)r3.xyz >> uint3(6, 6, 6);
	}
	if (r0.z == 0) {
		r0.y = (r0.y == 3) ? -1 : 0;
		if (r0.y != 0) {
			r0.z = 64 + -(icb[r0.x].y);
			r4 = r2.xyz * icb[r0.x].yyy;
			r4 = r0.zzz * r1.xyz + r4.xyz;
			r4 = r4.xyz + int3(32, 32, 32);
			r3 = (uint3)r4.xyz >> uint3(6, 6, 6);
		}
		if (r0.y == 0) {
			r0.y = 64 + -(icb[r0.x].z);
			r0.xzw = r2.xyz * icb[r0.x].zzz;
			r0.xyz = r0.yyy * r1.xyz + r0.xzw;
			r0.xyz = r0.xyz + int3(32, 32, 32);
			r3 = (uint3)r0.xyz >> uint3(6, 6, 6);
		}
	}
	r0.xy = r3.yz << int2(8, 16);
	r0.x = r0.x | r3.x;
	r0.x = r0.y | r0.x;
	o[sv_groupindex.x] = r0.x;
}
