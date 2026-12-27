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
	uint3 t0 = uint3(ids[sv_dispatchthreadid.x].y, ids[sv_dispatchthreadid.x + 1].x, ids[sv_dispatchthreadid.x + 2].x);
	uint t1 = ids[sv_dispatchthreadid.x + 3].y;
	uint2 t2;
	if (sv_dispatchthreadid.x < a) {
		t2 = uint2(ids[sv_dispatchthreadid.x].x, t0.x + b);
	} else {
		t2 = 0;
	}
	float2 t3;
	if (t2.x == 3) {
		t3 = 1;
	} else {
		if (t0.x < t2.x) {
			t3 = float2(s[t2.x], s[t2.y]);
		} else {
			int t4 = 3 * t2.y - 6;
			uint t5 = (uint)(0.166666672 * ((float)t4 - sqrt((float)(-12 * (t0.x - t2.x) + t4 * t4)) + 0.00100000005) + 1);
			uint t6 = t2.y - t5 - 1;
			uint t7 = t6 - t5;
			t2 = uint2(t0.x - t2.x - 3 * t6 * (t5 - 1), t6);
			if (t2.x < 3 * t7) {
				int t8 = t7 * -(t2.x / t7) + t2.x + t5;
				int t9 = (t2.x / t7) & 1 ? t8 : t5 - t8 + t2.y;
				uint t10 = (k * 2) - t9;
				t3 = float2(s[(int)t5 >= k ? k == 1 ? (k * 2) - t5 - 1 : (k * 2) - t5 : t5], s[t9 >= k ? k == 1 ? t10 - 1 : t10 : t9]);
			} else {
				t3 = 0.5;
			}
		}
	}
	o[sv_dispatchthreadid.x] = t3;
	o2[sv_dispatchthreadid.x] = t0.y * t0.z + t0.x + t1;
}
