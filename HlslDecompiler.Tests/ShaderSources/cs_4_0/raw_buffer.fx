uint count;

ByteAddressBuffer input : register(t0);
RWByteAddressBuffer output : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	if (sv_dispatchthreadid.x < count) {
		uint t0 = sv_dispatchthreadid.x * 8;
		uint2 t1 = input.Load2(t0);
		output.Store(sv_dispatchthreadid.x * 4, t1.x + t1.y);
	}
}
