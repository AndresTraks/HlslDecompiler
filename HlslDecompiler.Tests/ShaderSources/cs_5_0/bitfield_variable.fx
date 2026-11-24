uint off;
uint width;

StructuredBuffer<uint> i : register(t0);
RWStructuredBuffer<uint> o : register(u0);

[numthreads(16, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = i[sv_dispatchthreadid.x];
	o[sv_dispatchthreadid.x] = (t0 & ~(((1 << width) - 1) << 4)) | (((t0 >> off) & ((1 << width) - 1)) << 4);
}
