RWByteAddressBuffer lockBuf : register(u0);
RWStructuredBuffer<float> values : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = (float)sv_dispatchthreadid.x;
	uint t1 = ((sv_dispatchthreadid.x << 2) & 60);
	uint t2 = lockBuf.Load(t1);
	[loop]
	for (uint t3 = 0; t3 < 32; t3++) {
		uint t4;
		lockBuf.InterlockedCompareExchange(t1, t2, asuint(0.5 * t0 + asfloat(t2)), t4);
		if (t2 == t4) {
			break;
		}
		t2 = t4;
	}
	values[sv_dispatchthreadid.x] = asfloat(t2);
}
