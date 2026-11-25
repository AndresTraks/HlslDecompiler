StructuredBuffer<uint4> i : register(t0);
StructuredBuffer<float> f : register(t1);
RWStructuredBuffer<uint4> o : register(u0);

struct G0Element
{
	float4 m0;
	float4 m4;
	float4 m8;
};

groupshared G0Element g0[64];

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	int4 r0;
	int4 r1;
	r0.x = i[sv_groupindex.x].x;
	g0[sv_groupindex.x].m0.x = asfloat(r0.x);
	r0.x = asint(f[sv_groupindex.x]);
	r0.x = asint(asfloat(r0.x) * 3);
	g0[sv_groupindex.x].m4.x = asfloat(r0.x);
	r0.x = sv_groupindex.x + 64;
	r0.xyz = i[r0.x].xyz;
	g0[sv_groupindex.x].m8.xyz = asfloat(r0.xyz);
	GroupMemoryBarrierWithGroupSync();
	r0.x = (sv_groupindex.x & ~15) | (1 & 15);
	r0.y = asint(g0[r0.x].m8.x);
	r0.x = asint(g0[r0.x].m8.z);
	r0.xy = r0.xy << int2(9, 5);
	r0.xy = r0.xy & int2(122880, 7680);
	r0.z = sv_groupindex.x & 48;
	r1.xy = asint(g0[r0.z].m8.xy);
	r0.w = r1.x << 1;
	r1.x = ((uint)r1.y >> 7) & 1;
	r1.y = r0.x + r1.x;
	r0.x = r0.w & 480;
	r0.x = r0.x + 1;
	r0.x = r0.y + r0.x;
	r0.y = r0.z + 2;
	r0.y = asint(g0[r0.y].m8.y);
	r0.y = r0.y << 25;
	r1.x = (r0.y & ~536870911) | (r0.x & 536870911);
	r0.x = asint(g0[r0.z].m4.x);
	r1.w = asint(g0[r0.z].m0.x);
	r1.z = asint(asfloat(r0.x) + 1);
	o[sv_groupindex.x] = r1;
}
