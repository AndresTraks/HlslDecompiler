cbuffer C : register(b0)
{
	uint k;
};

StructuredBuffer<uint4> b : register(t0);
RWStructuredBuffer<uint4> u : register(u0);

[numthreads(1, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint4 t0;
	if (k != 0) {
		t0 = b[sv_dispatchthreadid.x].xwyz;
	} else {
		t0 = 0;
	}
	uint t1 = b[sv_dispatchthreadid.x + 1].w;
	uint4 t2;
	if (t1 >= t0.z) {
		uint t5 = t1 - t0.z;
		uint t3 = (uint)(0.166666672 * sqrt((float)(-12 * t5 + t0.w * t0.w)) + 1);
		uint t4 = t0.w - t3 - 1;
		t0.z = t3;
		t0.w = t4;
		t2.yz = uint2(-3 * t4 * (t3 - 1) + t5, t4 - t0.z);
		if (t2.y < 3 * t2.z) {
			t2.xw = uint2(t2.y / t2.z, 1);
		} else {
			t2.xyw = t2.z;
		}
	} else {
		t2 = 0;
	}
	u[sv_dispatchthreadid.x] = t0.xzwy + t2;
}
