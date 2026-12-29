RWByteAddressBuffer lockBuf : register(u0);
RWStructuredBuffer<float> values : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int2 r1;
	int r2;
	r0.x = asint((float)(uint)sv_dispatchthreadid.x);
	r0.y = (0 & ~(15 << 2)) | ((sv_dispatchthreadid.x << 2) & (15 << 2));
	r0.z = lockBuf.Load(r0.y);
	r0.w = r0.z;
	r1.x = 0;
	while (true) {
		r1.y = ((uint)r1.x >= 32) ? -1 : 0;
		if (r1.y != 0) break;
		r1.y = asint(asfloat(r0.x) * 0.5 + asfloat(r0.w));
		lockBuf.InterlockedCompareExchange(r0.y, r0.w, r1.y, r2);
		r1.y = (r0.w == r2.x) ? -1 : 0;
		if (r1.y != 0) {
			r0.w = r2.x;
			break;
		}
		r1.x = r1.x + 1;
		r0.w = r2.x;
	}
	values[sv_dispatchthreadid.x] = asfloat(r0.w);
}
