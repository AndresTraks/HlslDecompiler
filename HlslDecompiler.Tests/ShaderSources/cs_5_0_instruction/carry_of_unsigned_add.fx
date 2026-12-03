StructuredBuffer<uint4> deltas : register(t0);
RWStructuredBuffer<uint4> totals : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int2 r2;
	r0 = totals[sv_dispatchthreadid.x];
	r1 = deltas[sv_dispatchthreadid.x];
	r0.yw = r0.yw + r1.yw;
	uint2 second0 = (uint2)r1.xz;
	r1.xy = (uint2)r0.xz + second0;
	r2 = ((uint2)r0.xz + second0 < (uint2)r0.xz) ? 1 : 0;
	r1.zw = r0.yw + r2.xy;
	totals[sv_dispatchthreadid.x] = r1.xzyw;
}
