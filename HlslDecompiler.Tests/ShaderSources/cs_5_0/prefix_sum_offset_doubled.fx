StructuredBuffer<float> input : register(t0);
RWStructuredBuffer<float> output : register(u0);

groupshared float g0[256];

struct CS_IN
{
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_groupthreadid : SV_GroupThreadID;
};

[numthreads(128, 1, 1)]
void main(CS_IN i)
{
	uint t0 = i.sv_groupthreadid.x * 2;
	uint t1 = 256 * i.sv_groupid.x + t0;
	g0[t0] = input[t1];
	uint t2 = 2 * i.sv_groupthreadid.x + 1;
	uint t3 = t1 + 1;
	g0[t2] = input[t3];
	uint t4 = t0 + 2;
	uint t5 = 1;
	for (uint t6 = 128; t6 > 0; t6 = t6 >> 1) {
		GroupMemoryBarrierWithGroupSync();
		if (i.sv_groupthreadid.x < t6) {
			uint t7 = t4 * t5 - 1;
			g0[t7] = g0[t2 * t5 - 1] + g0[t7];
		}
		t5 = t5 * 2;
	}
	GroupMemoryBarrierWithGroupSync();
	output[t1] = g0[t0];
	output[t3] = g0[t2];
}
