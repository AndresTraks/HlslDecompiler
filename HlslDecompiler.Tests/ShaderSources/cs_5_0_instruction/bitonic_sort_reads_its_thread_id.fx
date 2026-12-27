RWStructuredBuffer<uint> keys : register(u0);

groupshared uint g0[128];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_groupid : SV_GroupID;
};

[numthreads(128, 1, 1)]
void main(CS_IN i)
{
	int4 r0;
	int4 r1;
	int4 r2;
	r0.x = i.sv_groupid.x * 128 + i.sv_groupindex.x;
	r0.y = keys[r0.x];
	g0[i.sv_groupindex.x] = r0.y;
	GroupMemoryBarrierWithGroupSync();
	r0.y = i.sv_groupindex.x;
	r0.z = 2;
	while (true) {
		r0.w = (128 < (uint)r0.z) ? -1 : 0;
		if (r0.w != 0) break;
		r0.w = (uint)r0.z >> 1;
		r1.x = r0.y;
		r1.y = r0.w;
		while (true) {
			r1.z = (0 >= (uint)r1.y) ? -1 : 0;
			if (r1.z != 0) break;
			r1.z = r1.y ^ r1.x;
			r1.w = g0[r1.x];
			r2.x = g0[r1.z];
			r2.y = r0.z & r1.x;
			r2.y = (r2.y == 0) ? -1 : 0;
			GroupMemoryBarrierWithGroupSync();
			r2.z = ((uint)r1.x < (uint)r1.z) ? -1 : 0;
			r2.w = ((uint)r2.x < (uint)r1.w) ? -1 : 0;
			r2.y = (r2.y == r2.w) ? -1 : 0;
			r2.y = r2.y & r2.z;
			if (r2.y != 0) {
				g0[r1.x] = r2.x;
				g0[r1.z] = r1.w;
			}
			GroupMemoryBarrierWithGroupSync();
			r1.y = (uint)r1.y >> 1;
		}
		r0.z = r0.z << 1;
	}
	r0.y = g0[i.sv_groupindex.x];
	keys[r0.x] = r0.y;
}
