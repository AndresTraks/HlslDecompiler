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
	uint2 t2 = uint2(2 * i.sv_groupthreadid.x, t1) + 1;
	g0[t2.x] = input[t2.y];
	uint t3 = t0 + 2;
	uint t4 = 1;
	for (uint t5 = 128; t5 > 0; t5 = t5 >> 1) {
		GroupMemoryBarrierWithGroupSync();
		if (i.sv_groupthreadid.x < t5) {
			uint t6 = t3 * t4 - 1;
			g0[t6] = g0[t2.x * t4 - 1] + g0[t6];
		}
		t4 = t4 * 2;
	}
	GroupMemoryBarrierWithGroupSync();
	output[t1] = g0[t0];
	output[t2.y] = g0[t2.x];
}
