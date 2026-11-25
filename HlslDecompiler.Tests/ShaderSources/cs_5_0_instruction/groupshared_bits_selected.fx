StructuredBuffer<uint4> i : register(t0);
StructuredBuffer<float> f : register(t1);
RWStructuredBuffer<uint4> o : register(u0);

struct G0Element
{
	float4 m0;
	float4 m4;
	float m8;
};

groupshared G0Element g0[64];

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	int4 r0;
	int4 r1;
	int4 r2;
	int4 r3;
	float4 r4;
	r0.xy = sv_groupindex.xx + int2(64, 128);
	r1 = i[r0.x];
	r0.x = i[r0.y].x;
	r0.x = (5 < (uint)r0.x) ? -1 : 0;
	r2 = i[sv_groupindex.x];
	r3 = r1 + -(r2);
	r0.yz = r3.xy * r3.xy;
	r0.y = r0.z + r0.y;
	r0.y = r3.z * r3.z + r0.y;
	r0.y = r3.w * r3.w + r0.y;
	r0.y = (7 < r0.y) ? -1 : 0;
	r3 = (r0.y != 0) ? r2 : r1;
	r4 = (r0.y != 0) ? asfloat(r1) : asfloat(r2);
	r2 = (r0.x != 0) ? asint(r4) : r2;
	r0 = (r0.x != 0) ? r3 : r1;
	g0[sv_groupindex.x].m4.yzw = (asfloat(r2)).xyz;
	g0[sv_groupindex.x].m8 = (asfloat(r2)).w;
	g0[sv_groupindex.x].m0 = asfloat(r0);
	GroupMemoryBarrierWithGroupSync();
	r0.xy = sv_groupindex.xx ^ int2(1, 2);
	r1 = asint(g0[r0.y].m0);
	r0 = asint(float4(g0[r0.x].m4.y, g0[r0.x].m4.z, g0[r0.x].m4.w, g0[r0.x].m8));
	r1 = r1 * int4(3, 3, 3, 3);
	r0 = r0 ^ r1;
	r1.x = asint(f[sv_groupindex.x]);
	r1.x = asint(asfloat(r1.x) * 3 + 1);
	r0 = r0 ^ r1.x;
	o[sv_groupindex.x] = r0;
}
