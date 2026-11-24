uint mode;

StructuredBuffer<float> inBuf : register(t0);
RWStructuredBuffer<uint> outBuf : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int3 r2;
	r0.x = asint(inBuf[sv_dispatchthreadid.x]);
	if (mode == 0) {
		r0.y = (uint)asfloat(r0.x);
		r0.y = r0.y + 1;
	} else {
		r0.x = (int)asfloat(r0.x);
		r0.x = r0.x + -1;
		r0.z = (255 >= (uint)r0.x) ? -1 : 0;
		r0.z = (r0.z != 0) ? 128 : 32768;
		r1.y = 0;
		r1.z = 0;
		r1.w = r0.z;
		r0.w = 0;
		r2.x = 0;
		while (true) {
			r2.y = (r0.w >= 8) ? -1 : 0;
			r2.x = 0;
			if (r2.y != 0) break;
			r2.y = r0.x & r1.w;
			r2.z = (r2.y != 0) ? -1 : 0;
			if (r2.y != 0) {
				r1.z = -1;
				r2.x = -1;
				break;
			}
			r1.x = r1.w >> 1;
			r0.w = r0.w + 1;
			r1.zw = r1.yx;
			r2.x = r2.z;
		}
		r0.z = r1.z & r2.x;
		r0.x = r0.x & r0.z;
		r0.y = (1 & ~(2147483647 << 1)) | ((r0.x << 1) & (2147483647 << 1));
	}
	outBuf[sv_dispatchthreadid.x] = r0.y;
}
