RWStructuredBuffer<uint> visits : register(u0);
RWStructuredBuffer<uint> odd : register(u1);
RWStructuredBuffer<float> values : register(u2);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int r0;
	r0 = visits.IncrementCounter();
	r0 = sv_dispatchthreadid.x & 1;
	if (r0.x != 0) {
		r0 = odd.DecrementCounter();
	}
	r0 = asint((float)(uint)sv_dispatchthreadid.x);
	values[sv_dispatchthreadid.x] = asfloat(r0.x);
}
