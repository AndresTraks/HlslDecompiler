StructuredBuffer<uint> keys : register(t0);
RWStructuredBuffer<uint> buckets : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = keys[sv_dispatchthreadid.x];
	uint t1 = t0 ? firstbithigh(t0) : 0;
	InterlockedAdd(buckets[t1], 1);
	buckets[sv_dispatchthreadid.x + 64] = ((f32tof16((float)countbits(t0)) << 16) | f32tof16(0.03125 * (float)t1)) ^ reversebits(firstbitlow(t0));
}
