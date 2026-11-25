StructuredBuffer<uint4> i : register(t0);
StructuredBuffer<float> f : register(t1);
RWStructuredBuffer<uint4> o : register(u0);

struct G0Element
{
	uint4 m0;
	uint4 m4;
	uint m8;
};

groupshared G0Element g0[64];

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	int4 r0;
	int4 r1;
	int2 r2;
	int4 r3;
	r0 = i[sv_groupindex.x];
	r0 = r0 & int4(255, 255, 255, 255);
	g0[sv_groupindex.x].m0 = r0;
	r1.x = sv_groupindex.x + 64;
	r1 = i[r1.x];
	r1 = r1 & int4(255, 255, 255, 255);
	g0[sv_groupindex.x].m4.yzw = (r1).xyz;
	g0[sv_groupindex.x].m8 = (r1).w;
	r2.x = asint(f[sv_groupindex.x]);
	r2.x = asint(asfloat(r2.x) * 3);
	g0[sv_groupindex.x].m4.x = r2.x;
	GroupMemoryBarrierWithGroupSync();
	r2.y = (sv_groupindex.x < 32) ? -1 : 0;
	if (r2.y != 0) {
		r2.y = sv_groupindex.x + 32;
		r3 = g0[r2.y].m0;
		r0 = min((uint4)r0, r3);
		r3 = uint4(g0[r2.y].m4.y, g0[r2.y].m4.z, g0[r2.y].m4.w, g0[r2.y].m8);
		r1 = max((uint4)r1, r3);
		r2.y = g0[r2.y].m4.x;
		r2.x = (asfloat(r2.y) < asfloat(r2.x)) ? -1 : 0;
		int4 swapped0 = r0;
		r0 = (r2.x != 0) ? swapped0 : r1;
		r1 = (r2.x != 0) ? r1 : swapped0;
		g0[sv_groupindex.x].m0 = r1;
		g0[sv_groupindex.x].m4.yzw = (r0).xyz;
		g0[sv_groupindex.x].m8 = (r0).w;
	}
	GroupMemoryBarrierWithGroupSync();
	r0.x = sv_groupindex.x & 31;
	r1 = g0[r0.x].m0;
	r0 = uint4(g0[r0.x].m4.y, g0[r0.x].m4.z, g0[r0.x].m4.w, g0[r0.x].m8);
	r0 = r0 * int4(3, 3, 3, 3);
	r0 = r0 ^ r1;
	r1.x = sv_groupindex.x ^ 1;
	r1.x = g0[r1.x].m4.x;
	r1.x = asint(asfloat(r1.x) * 0.5 + 1);
	r0 = r0 ^ r1.x;
	o[sv_groupindex.x] = r0;
}
