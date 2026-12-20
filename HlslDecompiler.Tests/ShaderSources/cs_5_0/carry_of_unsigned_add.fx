StructuredBuffer<uint4> deltas : register(t0);
RWStructuredBuffer<uint4> totals : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint4 t0 = deltas[sv_dispatchthreadid.x];
	uint4 t1 = totals[sv_dispatchthreadid.x];
	totals[sv_dispatchthreadid.x] = uint4(t0.x + t1.x, t0.y + t1.y + (t0.x + t1.x < t1.x ? 1 : 0), t0.z + t1.z, t0.w + t1.w + (t0.z + t1.z < t1.z ? 1 : 0));
}
