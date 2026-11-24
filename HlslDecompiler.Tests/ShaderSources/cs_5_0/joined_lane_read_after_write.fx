uint mode;

StructuredBuffer<float4> inBuf : register(t0);
RWStructuredBuffer<uint> outBuf : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint3 t0;
	if (mode != 0) {
		float4 t2 = inBuf[sv_dispatchthreadid.x];
		int4 t3 = (uint4)ceil(t2) * 2;
		t0.xy = uint2(max((uint)t3.w, mode & 4 ? 4 : 3), t3.x + t3.y + t3.z - 3);
		int t1 = t0.x >> 1;
		t0.z = t0.y + (mode & 4 ? 3 * ((t1 - 1) * t1 - t1 + 1) : 3 * t1 * (t1 - 1) + 1);
	} else {
		t0 = uint3(0, 0, 3);
	}
	if (t0.z != 3) {
		t0.x = t0.x * t0.y + t0.z;
	}
	outBuf[sv_dispatchthreadid.x] = t0.x;
}
