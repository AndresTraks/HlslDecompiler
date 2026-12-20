uint mode;

StructuredBuffer<float4> inBuf : register(t0);
RWStructuredBuffer<uint> outBuf : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint3 t0;
	if (mode != 0) {
		float4 t1 = inBuf[sv_dispatchthreadid.x];
		int4 t2 = (uint4)ceil(t1) * 2;
		t0.xy = uint2(max((uint)t2.w, mode & 4 ? 4 : 3), t2.x + t2.y + t2.z - 3);
		int t3 = t0.x >> 1;
		t0.z = t0.y + (mode & 4 ? 3 * (t3 * (t3 - 1) - t3 + 1) : 3 * t3 * (t3 - 1) + 1);
	} else {
		t0 = uint3(0, 0, 3);
	}
	if (t0.z != 3) {
		t0.x = t0.x * t0.y + t0.z;
	}
	outBuf[sv_dispatchthreadid.x] = t0.x;
}
