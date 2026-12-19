RWStructuredBuffer<uint> lock : register(u0);
RWStructuredBuffer<uint> o : register(u1);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = 0;
	int t1 = 0;
	while (t0 < 4) {
		uint t2 = t0 + 1;
		uint t3;
		InterlockedCompareExchange(lock[0], t0, t2, t3);
		if (t0 == t3) {
			t1 = t3;
			break;
		}
		t0 = t2;
		t1 = t3;
	}
	o[sv_dispatchthreadid.x] = 3 * t1;
}
