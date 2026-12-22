typedef row_major uint2x3 RowsElement;

RWStructuredBuffer<uint2x3> columns : register(u0);
RWStructuredBuffer<RowsElement> rows : register(u1);
RWStructuredBuffer<uint4> counts : register(u2);

groupshared uint4 g0;

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	if (sv_dispatchthreadid.x == 0) {
		g0.x = 0;
		g0.y = 0;
		g0.z = 0;
		g0.w = 0;
	}
	GroupMemoryBarrierWithGroupSync();
	InterlockedAdd(g0.z, sv_dispatchthreadid.x);
	r0.x = 1 << sv_dispatchthreadid.x;
	r1.xz = sv_dispatchthreadid.xx;
	r1.yw = int2(20, 8);
	InterlockedOr(columns[r1.x]._m12, r0.x);
	InterlockedOr(rows[r1.x]._m12, r0.x);
	InterlockedMax(columns[r1.z]._m01, (uint)sv_dispatchthreadid.x);
	r0.x = sv_dispatchthreadid.x;
	r0.y = 4;
	InterlockedMax(rows[r0.x]._m01, (uint)sv_dispatchthreadid.x);
	GroupMemoryBarrierWithGroupSync();
	r0.x = g0.x;
	r0.y = g0.y;
	r0.z = g0.z;
	r0.w = g0.w;
	counts[sv_dispatchthreadid.x] = r0;
}
