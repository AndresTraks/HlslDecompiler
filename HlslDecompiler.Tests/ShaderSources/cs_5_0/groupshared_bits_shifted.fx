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
	g0[sv_groupindex].m0.x = asfloat(i[sv_groupindex].x);
	g0[sv_groupindex].m4.x = 3 * f[sv_groupindex];
	g0[sv_groupindex].m8.xyz = asfloat(i[sv_groupindex + 64].xyz);
	GroupMemoryBarrierWithGroupSync();
	uint t0 = sv_groupindex & 48;
	uint t1 = (sv_groupindex & ~15) | (1 & 15);
	int2 t2 = asint(g0[t0].m8.xy);
	o[sv_groupindex] = uint4(((asint(g0[t0 + 2].m8.y) * 33554432) & ~536870911) | (((t2.x * 2) & 480) + 1 + ((asint(g0[t1].m8.x) * 32) & 7680) & 536870911), (((uint)t2.y >> 7) & 1) + ((asint(g0[t1].m8.z) * 512) & 122880), asuint(g0[t0].m4.x + 1), asuint(g0[t0].m0.x));
}
