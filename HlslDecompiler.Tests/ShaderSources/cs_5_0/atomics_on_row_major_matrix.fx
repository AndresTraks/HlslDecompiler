typedef row_major uint2x3 RowsElement;

RWStructuredBuffer<uint2x3> columns : register(u0);
RWStructuredBuffer<RowsElement> rows : register(u1);
RWStructuredBuffer<uint4> counts : register(u2);

groupshared int4 g0;

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	if (sv_dispatchthreadid.x == 0) {
		g0.x = 0;
		g0.y = 0;
		g0.z = 0;
		g0.w = 0;
	}
	GroupMemoryBarrierWithGroupSync();
	InterlockedAdd(g0.z, sv_dispatchthreadid.x);
	int t0 = 1 << sv_dispatchthreadid.x;
	InterlockedOr(columns[sv_dispatchthreadid.x]._m12, t0);
	InterlockedOr(rows[sv_dispatchthreadid.x]._m12, t0);
	InterlockedMax(columns[sv_dispatchthreadid.x]._m01, sv_dispatchthreadid.x);
	InterlockedMax(rows[sv_dispatchthreadid.x]._m01, sv_dispatchthreadid.x);
	GroupMemoryBarrierWithGroupSync();
	counts[sv_dispatchthreadid.x] = int4(g0.x, g0.y, g0.z, g0.w);
}
