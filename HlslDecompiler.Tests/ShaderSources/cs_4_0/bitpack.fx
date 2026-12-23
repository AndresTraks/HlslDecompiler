uint count;

ByteAddressBuffer source : register(t0);
RWByteAddressBuffer target : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	if (sv_dispatchthreadid.x >= count) return;
	uint t0 = sv_dispatchthreadid.x * 4;
	uint t1 = source.Load(t0);
	uint t2 = 77 * (t1 >> 24) + 151 * ((t1 >> 16) & 255) + 28 * ((t1 >> 8) & 255);
	uint t3 = t2 >> 8;
	target.Store(t0, t3 * 65536 + t3 * 16777216 + (t2 & 0xff00) + (t1 & 255));
}
