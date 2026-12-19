cbuffer c : register(b0)
{
	uint a;
	uint b;
	int k;
};

StructuredBuffer<uint2> ids : register(t0);
StructuredBuffer<float> s : register(t1);
RWStructuredBuffer<float2> o : register(u0);
RWStructuredBuffer<uint> o2 : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint4 t0 = uint4(ids[sv_dispatchthreadid.x].y, ids[sv_dispatchthreadid.x + 1].x, ids[sv_dispatchthreadid.x + 2].x, ids[sv_dispatchthreadid.x + 3].y);
	uint2 t1;
	if (sv_dispatchthreadid.x < a) {
		t1 = uint2(ids[sv_dispatchthreadid.x].x, t0.x + b);
	} else {
		t1 = 0;
	}
	float2 t2;
	if (t1.x == 3) {
		t2 = 1;
	} else {
		if (t0.x < t1.x) {
			t2 = float2(s[t1.x], s[t1.y]);
		} else {
			int t5 = 3 * t1.y - 6;
			int t3 = (uint)(0.166666672 * ((float)t5 - sqrt((float)(-12 * (t0.x - t1.x) + t5 * t5)) + 0.00100000005) + 1);
			int t4 = t1.y - t3 - 1;
			uint t6 = t4 - t3;
			t1 = uint2(t0.x - t1.x - 3 * t4 * (t3 - 1), t4);
			if (t1.x < 3 * t6) {
				int t7 = t6 * -(t1.x / t6) + t1.x + t3;
				int t8 = t1.x / t6 & 1 ? t7 : t3 - t7 + t1.y;
				int t9 = (k * 2) - t8;
				t2 = float2(s[t3 >= k ? k == 1 ? (k * 2) - t3 - 1 : (k * 2) - t3 : t3], s[t8 >= k ? k == 1 ? t9 - 1 : t9 : t8]);
			} else {
				t2 = 0.5;
			}
		}
	}
	o[sv_dispatchthreadid.x] = t2;
	o2[sv_dispatchthreadid.x] = t0.y * t0.z + t0.x + t0.w;
}
