RWStructuredBuffer<uint> result : register(u0);

groupshared uint4 g0;

[numthreads(4, 1, 1)]
void main(uint3 sv_groupthreadid : SV_GroupThreadID)
{
	uint t0 = sv_groupthreadid.x * 4;
	g0[sv_groupthreadid.x] = 3 * sv_groupthreadid.x;
	uint t1 = 12 - t0;
	GroupMemoryBarrierWithGroupSync();
	InterlockedAdd(g0[t1 >> 2], 5);
	GroupMemoryBarrierWithGroupSync();
	result[sv_groupthreadid.x] = g0.x;
}
