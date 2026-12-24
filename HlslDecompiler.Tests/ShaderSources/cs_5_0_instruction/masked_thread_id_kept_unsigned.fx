RWStructuredBuffer<uint> locks : register(u0);
RWStructuredBuffer<float> values : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int3 r0;
	int r1;
	r0.x = sv_dispatchthreadid.x & 255;
	r0.z = sv_dispatchthreadid.x + 1;
	r0.y = 0;
	InterlockedCompareExchange(locks[r0.x], 0, r0.z, r1);
	if (r1.x == 0) {
		r0.z = asint((float)(uint)sv_dispatchthreadid.x);
		values[r0.x] = asfloat(r0.z);
	} else {
		r0.z = r1.x | -2147483648;
		InterlockedCompareStore(locks[r0.x], r1.x, r0.z);
	}
}
