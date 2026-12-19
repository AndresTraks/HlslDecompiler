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
	g0[sv_groupindex].m0 = i[sv_groupindex];
	uint4 t0 = i[sv_groupindex + 128];
	g0[sv_groupindex].m4 = uint4(asuint(3 * f[sv_groupindex]), i[sv_groupindex + 64].x, i[sv_groupindex + 64].y, i[sv_groupindex + 64].z);
	g0[sv_groupindex].m8 = i[sv_groupindex + 64].w;
	GroupMemoryBarrierWithGroupSync();
	uint t1 = sv_groupindex & 48;
	uint t2 = g0[(sv_groupindex & ~15) | (1 & 15)].m0.y;
	uint4 t3 = uint4(g0[t1].m4.y, g0[t1].m4.z, g0[t1].m4.w, g0[t1].m8);
	int4 t4 = g0[t1].m0 - t3;
	o[sv_groupindex] = uint4(t4.z * (t0.z - t3.z) + dot(t4.xy, t0.xy - t3.xy), t4.w * (t0.w - t3.w), asuint(asfloat(g0[t1].m4.x) + 1), t2 + 7);
}
