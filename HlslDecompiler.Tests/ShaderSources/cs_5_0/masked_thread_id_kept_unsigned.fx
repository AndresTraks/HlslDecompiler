RWStructuredBuffer<uint> locks : register(u0);
RWStructuredBuffer<float> values : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = sv_dispatchthreadid.x & 255;
	uint t1;
	InterlockedCompareExchange(locks[t0], 0, sv_dispatchthreadid.x + 1, t1);
	if (t1 == 0) {
		values[t0] = (float)sv_dispatchthreadid.x;
	} else {
		InterlockedCompareStore(locks[t0], t1, t1 | 0x80000000);
	}
}
