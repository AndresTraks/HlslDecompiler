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
		int t3 = t2 <= 255 ? 128 : 32768;
		int t4 = 0;
		int t5 = 0;
		for (int t6 = 0; t6 < 8; t6 = t6 + 1) {
			t4 = 0;
			int t7 = t2 & t3;
			t4 = (t7 != 0 ? -1 : 0);
			if (t7 != 0) {
				t4 = -1;
				t5 = -1;
				break;
			}
			t3 = t3 >> 1;
			t5 = 0;
		}
		t1 = (1 & 1) | (((t2 & (t4 & t5)) << 1) & -2);
	}
	outBuf[sv_dispatchthreadid.x] = t1;
}
