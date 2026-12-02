RWStructuredBuffer<uint2x3> columns : register(u0);
RWStructuredBuffer<uint4> counts : register(u2);

groupshared int g0[4];

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	if (sv_dispatchthreadid.x == 0) {
		g0[0] = 0;
		g0[1] = 0;
		g0[2] = 0;
		g0[3] = 0;
	}
	GroupMemoryBarrierWithGroupSync();
	InterlockedAdd(g0[2], sv_dispatchthreadid.x);
	r0.x = 1 << sv_dispatchthreadid.x;
	r1.xz = sv_dispatchthreadid.xx;
	r1.yw = int2(20, 8);
	InterlockedOr(columns[r1.x]._m12, r0.x);
	InterlockedMax(columns[r1.z]._m01, (uint)sv_dispatchthreadid.x);
	GroupMemoryBarrierWithGroupSync();
	r0.x = g0[0];
	r0.y = g0[1];
	r0.z = g0[2];
	r0.w = g0[3];
	counts[sv_dispatchthreadid.x] = r0;
}
