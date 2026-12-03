StructuredBuffer<uint2x2> pairs : register(t0);
RWStructuredBuffer<uint4> result : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	r0 = uint4(transpose(pairs[sv_dispatchthreadid.x])[0].x, transpose(pairs[sv_dispatchthreadid.x])[0].y, transpose(pairs[sv_dispatchthreadid.x])[1].x, transpose(pairs[sv_dispatchthreadid.x])[1].y);
	r0 = r0 | int4(1073741825, 1073741825, 1073741825, 1073741825);
	result[sv_dispatchthreadid.x] = r0;
}
