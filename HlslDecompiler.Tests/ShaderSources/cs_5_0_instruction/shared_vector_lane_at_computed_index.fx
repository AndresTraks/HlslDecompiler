RWStructuredBuffer<uint> result : register(u0);

groupshared uint4 g0;

[numthreads(4, 1, 1)]
void main(uint3 sv_groupthreadid : SV_GroupThreadID)
{
	int2 r0;
	r0.x = sv_groupthreadid.x * 3;
	r0.y = sv_groupthreadid.x << 2;
	g0[r0.y / 4] = r0.x;
	r0.x = -(r0.y) + 12;
	GroupMemoryBarrierWithGroupSync();
	InterlockedAdd(g0[r0.x / 4], 5);
	GroupMemoryBarrierWithGroupSync();
	r0.x = g0.x;
	result[sv_groupthreadid.x] = r0.x;
}
