RWStructuredBuffer<uint> visits : register(u0);
RWStructuredBuffer<uint> odd : register(u1);
RWStructuredBuffer<float> values : register(u2);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = sv_dispatchthreadid.x & 1;
	visits.IncrementCounter();
	if (t0 != 0) {
		odd.DecrementCounter();
	}
	values[sv_dispatchthreadid.x] = (float)sv_dispatchthreadid.x;
}
