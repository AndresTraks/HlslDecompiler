RWStructuredBuffer<uint> bits : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = bits[sv_dispatchthreadid.x];
	bits[sv_dispatchthreadid.x] = firstbithigh(t0) * 65536 + ((countbits(t0) & 255) | (firstbitlow(t0) << 8)) + ((reversebits(t0) & ((1 << sv_dispatchthreadid.x) - 1)) << 24);
}
