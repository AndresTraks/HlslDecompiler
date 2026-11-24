uint mode;

StructuredBuffer<float> inBuf : register(t0);
RWStructuredBuffer<uint> outBuf : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = inBuf[sv_dispatchthreadid.x];
	int t1;
	if (mode == 0) {
		t1 = (uint)t0 + 1;
	} else {
		uint t2 = (int)t0 - 1;
		int t3 = 0;
		int2 t4 = int2(0, t2 <= 255 ? 128 : 32768);
		for (int t5 = 0; t5 < 8; t5 = t5 + 1) {
			t3 = 0;
			int t6 = t2 & t4.y;
			t3 = (t6 != 0 ? -1 : 0);
			if (t6 != 0) {
				t3 = -1;
				t4.x = -1;
				break;
			}
			t4 = int2(0, t4.y >> 1);
		}
		t1 = (1 & 1) | (((t2 & (t3 & t4.x)) << 1) & -2);
	}
	outBuf[sv_dispatchthreadid.x] = t1;
}
