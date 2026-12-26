cbuffer C : register(b0)
{
	uint n;
	uint target;
};

StructuredBuffer<uint> inp : register(t0);
RWStructuredBuffer<uint> outp : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	if (sv_dispatchthreadid.x >= n) return;
	uint t0 = inp[sv_dispatchthreadid.x];
	uint t1 = -1;
	[loop]
	for (uint t2 = 0; t2 < 32; t2++) {
		uint t3 = t2 * 4;
		uint t4 = (t0 >> t2) & 15;
		[loop]
		for (uint t5 = 0; t5 < 4; t5++) {
			if (t4 == t5 + target) {
				t1 = t3 + t5;
				break;
			}
		}
		if (t1 != 0xffffffff) {
			break;
		}
	}
	if (t1 == 0xffffffff) return;
	outp[sv_dispatchthreadid.x] = t1;
}
