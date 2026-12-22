RWStructuredBuffer<uint> bits : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	r0.x = bits[sv_dispatchthreadid.x];
	r0.y = (uint)r0.x != 0 ? 31 - firstbithigh((uint)r0.x) : -1;
	r0.y = r0.y << 16;
	r0.y = -(r0.y) + 2031616;
	r0.y = (r0.x != 0) ? r0.y : -65536;
	r0.z = countbits(r0.x);
	r0.w = firstbitlow(r0.x);
	r0.x = reversebits(r0.x);
	r0.x = (0 & ~(((1 << sv_dispatchthreadid.x) - 1) << 24)) | ((r0.x << 24) & (((1 << sv_dispatchthreadid.x) - 1) << 24));
	r0.z = (r0.z & ~(16777215 << 8)) | ((r0.w << 8) & (16777215 << 8));
	r0.y = r0.y + r0.z;
	r0.x = r0.x + r0.y;
	bits[sv_dispatchthreadid.x] = r0.x;
}
