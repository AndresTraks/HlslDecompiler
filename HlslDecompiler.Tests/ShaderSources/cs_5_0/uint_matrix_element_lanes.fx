StructuredBuffer<uint2x2> pairs : register(t0);
RWStructuredBuffer<uint4> result : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint4 t0 = uint4(transpose(pairs[sv_dispatchthreadid.x])[0].x, transpose(pairs[sv_dispatchthreadid.x])[0].y, transpose(pairs[sv_dispatchthreadid.x])[1].x, transpose(pairs[sv_dispatchthreadid.x])[1].y);
	result[sv_dispatchthreadid.x] = t0 | 1073741825;
}
