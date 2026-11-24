uint mode;

StructuredBuffer<float4> inBuf : register(t0);
RWStructuredBuffer<uint> outBuf : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int2 r1;
	if (mode != 0) {
		r0 = asint(inBuf[sv_dispatchthreadid.x]);
		r0 = asint(ceil(asfloat(r0)));
		r0 = (uint4)asfloat(r0);
		r0 = r0 << int4(1, 1, 1, 1);
		r0.x = r0.y + r0.x;
		r0.x = r0.z + r0.x;
		r0.y = r0.x + -3;
		r0.z = mode & 4;
		r1.x = (r0.z != 0) ? 4 : 3;
		r0.x = max((uint)r0.w, r1.x);
		r0.w = (uint)r0.x >> 1;
		r1.x = r0.w + -1;
		r1.y = r0.w * r1.x;
		r0.w = r1.x * r0.w + -(r0.w);
		r0.w = r0.w + 1;
		r0.w = r0.w * 3;
		r1.x = r1.y * 3 + 1;
		r0.z = (r0.z != 0) ? r0.w : r1.x;
		r0.z = r0.z + r0.y;
	} else {
		r0.xyz = int3(0, 0, 3);
	}
	r0.w = (r0.z == 3) ? -1 : 0;
	if (r0.w == 0) {
		r0.x = r0.y * r0.x + r0.z;
	}
	outBuf[sv_dispatchthreadid.x] = r0.x;
}
