RWBuffer<int> counts : register(u0);
RWBuffer<uint2> pairs : register(u1);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	counts[sv_dispatchthreadid.x] = int4(-3, -3, -3, -3);
	pairs[sv_dispatchthreadid.x] = int4(7, 1, 7, 7);
}
