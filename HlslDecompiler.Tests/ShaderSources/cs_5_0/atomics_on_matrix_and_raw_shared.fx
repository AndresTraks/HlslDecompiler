RWStructuredBuffer<uint2x3> columns : register(u0);
RWStructuredBuffer<uint4> counts : register(u2);

groupshared int g0[4];

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	if (sv_dispatchthreadid.x == 0) {
		g0[0] = 0;
		g0[1] = 0;
		g0[2] = 0;
		g0[3] = 0;
	}
	GroupMemoryBarrierWithGroupSync();
	InterlockedAdd(g0[2], sv_dispatchthreadid.x);
	InterlockedOr(columns[sv_dispatchthreadid.x]._m12, 1 << sv_dispatchthreadid.x);
	InterlockedMax(columns[sv_dispatchthreadid.x]._m01, sv_dispatchthreadid.x);
	GroupMemoryBarrierWithGroupSync();
	counts[sv_dispatchthreadid.x] = int4(g0[0], g0[1], g0[2], g0[3]);
}
